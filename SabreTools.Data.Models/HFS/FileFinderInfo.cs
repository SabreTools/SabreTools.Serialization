namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Finder information of a file (FInfo), 16 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-464.html"/>
    public sealed class FileFinderInfo
    {
        /// <summary>
        /// File type (fdType)
        /// </summary>
        public byte[] FileType { get; set; } = new byte[4];

        /// <summary>
        /// File creator (fdCreator)
        /// </summary>
        public byte[] Creator { get; set; } = new byte[4];

        /// <summary>
        /// Finder flags (fdFlags)
        /// </summary>
        public FinderFlags Flags { get; set; }

        /// <summary>
        /// Location of the icon in its window (fdLocation)
        /// </summary>
        public Point Location { get; set; } = new();

        /// <summary>
        /// Window that contains the file (fdFldr)
        /// </summary>
        public short Folder { get; set; }
    }
}
