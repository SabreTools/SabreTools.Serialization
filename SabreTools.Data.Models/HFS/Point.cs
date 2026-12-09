namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// QuickDraw point, used by the Finder information
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-464.html"/>
    public sealed class Point
    {
        /// <summary>
        /// Vertical coordinate
        /// </summary>
        public short V { get; set; }

        /// <summary>
        /// Horizontal coordinate
        /// </summary>
        public short H { get; set; }
    }
}
