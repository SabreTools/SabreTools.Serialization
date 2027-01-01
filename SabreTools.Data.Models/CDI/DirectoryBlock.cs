namespace SabreTools.Data.Models.CDI
{
    /// <summary>
    /// One block of a directory
    /// </summary>
    /// <remarks>A directory record never continues in the next block</remarks>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    public sealed class DirectoryBlock
    {
        /// <summary>
        /// Directory records of the block
        /// </summary>
        /// <remarks>The first two records of a directory are the directory itself and its parent directory</remarks>
        public DirectoryRecord[] DirectoryRecords { get; set; } = [];

        /// <summary>
        /// The bytes behind the directory records, up to the end of the block
        /// </summary>
        /// <remarks>All bytes of the block if it has no directory records</remarks>
        public byte[] UnusedBytes { get; set; } = [];
    }
}
