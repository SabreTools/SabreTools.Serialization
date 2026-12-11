namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Finder information of a directory (DInfo), 16 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-466.html"/>
    public sealed class DirectoryFinderInfo
    {
        /// <summary>
        /// Rectangle of the window (frRect)
        /// </summary>
        public Rect Rect { get; set; } = new();

        /// <summary>
        /// Finder flags (frFlags)
        /// </summary>
        public FinderFlags Flags { get; set; }

        /// <summary>
        /// Location of the icon in its window (frLocation)
        /// </summary>
        public Point Location { get; set; } = new();

        /// <summary>
        /// View of the window (frView)
        /// </summary>
        public short View { get; set; }
    }
}
