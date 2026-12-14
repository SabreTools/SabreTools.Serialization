namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// QuickDraw rectangle, used by the Finder information
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-466.html"/>
    public sealed class Rect
    {
        /// <summary>
        /// Top coordinate
        /// </summary>
        public short Top { get; set; }

        /// <summary>
        /// Left coordinate
        /// </summary>
        public short Left { get; set; }

        /// <summary>
        /// Bottom coordinate
        /// </summary>
        public short Bottom { get; set; }

        /// <summary>
        /// Right coordinate
        /// </summary>
        public short Right { get; set; }
    }
}
