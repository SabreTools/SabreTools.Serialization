namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Extended Finder information of a directory (DXInfo), 16 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-467.html"/>
    public sealed class ExtendedDirectoryFinderInfo
    {
        /// <summary>
        /// Scroll position (frScroll)
        /// </summary>
        public Point ScrollPosition { get; set; } = new();

        /// <summary>
        /// Chain of directory IDs of open directories (frOpenChain)
        /// </summary>
        public int OpenChain { get; set; }

        /// <summary>
        /// Script code of the name (frScript)
        /// </summary>
        public byte Script { get; set; }

        /// <summary>
        /// Extended flags (frXFlags)
        /// </summary>
        public byte ExtendedFlags { get; set; }

        /// <summary>
        /// Comment ID (frComment)
        /// </summary>
        public short CommentID { get; set; }

        /// <summary>
        /// Directory ID of the home directory (frPutAway)
        /// </summary>
        public uint PutAway { get; set; }
    }
}
