namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Catalog file record (HFSPlusCatalogFile), 248 bytes
    /// </summary>
    /// <remarks>The Finder information has the layout of the HFS Finder information</remarks>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFileRecord"/>
    public sealed class FileRecord : CatalogRecord
    {
        /// <summary>
        /// File flags (flags)
        /// </summary>
        public CatalogRecordFlags Flags { get; set; }

        /// <summary>
        /// Reserved (reserved1)
        /// </summary>
        public uint Reserved1 { get; set; }

        /// <summary>
        /// Catalog node ID of the file (fileID)
        /// </summary>
        public uint FileID { get; set; }

        /// <summary>
        /// Date and time of creation (createDate)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of the last change of a fork (contentModDate)
        /// </summary>
        public uint ContentModificationDate { get; set; }

        /// <summary>
        /// Date and time of the last change of the catalog record (attributeModDate)
        /// </summary>
        public uint AttributeModificationDate { get; set; }

        /// <summary>
        /// Date and time of the last access (accessDate)
        /// </summary>
        public uint AccessDate { get; set; }

        /// <summary>
        /// Date and time of the last backup (backupDate)
        /// </summary>
        public uint BackupDate { get; set; }

        /// <summary>
        /// Owner and permissions (permissions)
        /// </summary>
        public BSDInfo Permissions { get; set; } = new();

        /// <summary>
        /// Finder information (userInfo)
        /// </summary>
        public HFS.FileFinderInfo FinderInfo { get; set; } = new();

        /// <summary>
        /// Extended Finder information (finderInfo)
        /// </summary>
        public HFS.ExtendedFileFinderInfo ExtendedFinderInfo { get; set; } = new();

        /// <summary>
        /// Text encoding of the name, a hint for converting it to a Mac OS encoding (textEncoding)
        /// </summary>
        public uint TextEncoding { get; set; }

        /// <summary>
        /// Reserved (reserved2)
        /// </summary>
        public uint Reserved2 { get; set; }

        /// <summary>
        /// Data fork (dataFork)
        /// </summary>
        public ForkData DataFork { get; set; } = new();

        /// <summary>
        /// Resource fork (resourceFork)
        /// </summary>
        public ForkData ResourceFork { get; set; } = new();
    }
}
