namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Leaf node of the extents overflow file
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-106.html"/>
    public sealed class ExtentsLeafNode : Node
    {
        /// <summary>
        /// Leaf records, in key order
        /// </summary>
        public ExtentsRecord[] Records { get; set; } = [];

        /// <summary>
        /// Free space, the bytes between the last record and the record offsets
        /// </summary>
        public byte[] FreeSpace { get; set; } = [];
    }
}
