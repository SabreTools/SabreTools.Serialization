namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Catalog directory record (cdrDirRec), 70 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
    public sealed class DirectoryRecord : CatalogRecord
    {
        /// <summary>
        /// Directory flags (dirFlags)
        /// </summary>
        public ushort Flags { get; set; }

        /// <summary>
        /// Number of files and directories in the directory (dirVal)
        /// </summary>
        public ushort Valence { get; set; }

        /// <summary>
        /// Directory ID (dirDirID)
        /// </summary>
        public uint DirectoryID { get; set; }

        /// <summary>
        /// Date and time of creation (dirCrDat)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of last modification (dirMdDat)
        /// </summary>
        public uint ModificationDate { get; set; }

        /// <summary>
        /// Date and time of last backup (dirBkDat)
        /// </summary>
        public uint BackupDate { get; set; }

        /// <summary>
        /// Finder information (dirUsrInfo)
        /// </summary>
        public DirectoryFinderInfo FinderInfo { get; set; } = new();

        /// <summary>
        /// Extended Finder information (dirFndrInfo)
        /// </summary>
        public ExtendedDirectoryFinderInfo ExtendedFinderInfo { get; set; } = new();

        /// <summary>
        /// Reserved (dirResrv), 16 bytes
        /// </summary>
        public byte[] Reserved2 { get; set; } = new byte[16];
    }
}
