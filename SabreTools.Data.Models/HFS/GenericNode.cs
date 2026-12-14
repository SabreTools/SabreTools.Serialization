namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Leaf node whose records are not parsed, because its record offsets do not describe records that follow each
    /// other from the node descriptor, or because one of its records cannot be read
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
    public sealed class GenericNode : Node
    {
        /// <summary>
        /// Records and free space, the bytes between the node descriptor and the record offsets
        /// </summary>
        /// <remarks>All bytes after the node descriptor if the record offsets do not fit in the node</remarks>
        public byte[] Data { get; set; } = [];
    }
}
