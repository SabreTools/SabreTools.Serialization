namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Catalog folder record (HFSPlusCatalogFolder), 88 bytes
    /// </summary>
    /// <remarks>The Finder information has the layout of the HFS Finder information</remarks>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFolderRecord"/>
    public sealed class FolderRecord : CatalogRecord
    {
        /// <summary>
        /// Folder flags (flags)
        /// </summary>
        public CatalogRecordFlags Flags { get; set; }

        /// <summary>
        /// Number of files and folders directly in the folder (valence)
        /// </summary>
        public uint Valence { get; set; }

        /// <summary>
        /// Catalog node ID of the folder (folderID)
        /// </summary>
        public uint FolderID { get; set; }

        /// <summary>
        /// Date and time of creation (createDate)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of the last change of the contents (contentModDate)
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
        public HFS.DirectoryFinderInfo FinderInfo { get; set; } = new();

        /// <summary>
        /// Extended Finder information (finderInfo)
        /// </summary>
        public HFS.ExtendedDirectoryFinderInfo ExtendedFinderInfo { get; set; } = new();

        /// <summary>
        /// Text encoding of the name, a hint for converting it to a Mac OS encoding (textEncoding)
        /// </summary>
        public uint TextEncoding { get; set; }

        /// <summary>
        /// Reserved (reserved)
        /// </summary>
        public uint Reserved { get; set; }
    }
}
