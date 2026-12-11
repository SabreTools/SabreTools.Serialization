namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Extended Finder information of a file (FXInfo), 16 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-465.html"/>
    public sealed class ExtendedFileFinderInfo
    {
        /// <summary>
        /// Icon ID (fdIconID)
        /// </summary>
        public short IconID { get; set; }

        /// <summary>
        /// Reserved (fdUnused), 6 bytes
        /// </summary>
        public byte[] Reserved { get; set; } = new byte[6];

        /// <summary>
        /// Script code of the name (fdScript)
        /// </summary>
        public byte Script { get; set; }

        /// <summary>
        /// Extended flags (fdXFlags)
        /// </summary>
        public byte ExtendedFlags { get; set; }

        /// <summary>
        /// Comment ID (fdComment)
        /// </summary>
        public short CommentID { get; set; }

        /// <summary>
        /// Directory ID of the home directory (fdPutAway)
        /// </summary>
        public uint PutAway { get; set; }
    }
}
