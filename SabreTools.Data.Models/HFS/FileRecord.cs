namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Catalog file record (cdrFilRec), 102 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
    public sealed class FileRecord : CatalogRecord
    {
        /// <summary>
        /// File flags (filFlags), bit 0 set if the file is locked
        /// </summary>
        public byte Flags { get; set; }

        /// <summary>
        /// File type, should be 0 (filTyp)
        /// </summary>
        public byte FileType { get; set; }

        /// <summary>
        /// Finder information (filUsrWds)
        /// </summary>
        public FileFinderInfo FinderInfo { get; set; } = new();

        /// <summary>
        /// File ID (filFlNum)
        /// </summary>
        public uint FileID { get; set; }

        /// <summary>
        /// First allocation block of the data fork (filStBlk)
        /// </summary>
        public ushort DataStartBlock { get; set; }

        /// <summary>
        /// Logical end of file of the data fork (filLgLen)
        /// </summary>
        public uint DataLogicalLength { get; set; }

        /// <summary>
        /// Physical end of file of the data fork (filPyLen)
        /// </summary>
        public uint DataPhysicalLength { get; set; }

        /// <summary>
        /// First allocation block of the resource fork (filRStBlk)
        /// </summary>
        public ushort ResourceStartBlock { get; set; }

        /// <summary>
        /// Logical end of file of the resource fork (filRLgLen)
        /// </summary>
        public uint ResourceLogicalLength { get; set; }

        /// <summary>
        /// Physical end of file of the resource fork (filRPyLen)
        /// </summary>
        public uint ResourcePhysicalLength { get; set; }

        /// <summary>
        /// Date and time of creation (filCrDat)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of last modification (filMdDat)
        /// </summary>
        public uint ModificationDate { get; set; }

        /// <summary>
        /// Date and time of last backup (filBkDat)
        /// </summary>
        public uint BackupDate { get; set; }

        /// <summary>
        /// Extended Finder information (filFndrInfo)
        /// </summary>
        public ExtendedFileFinderInfo ExtendedFinderInfo { get; set; } = new();

        /// <summary>
        /// Clump size (filClpSize)
        /// </summary>
        public ushort ClumpSize { get; set; }

        /// <summary>
        /// First extent record of the data fork (filExtRec)
        /// </summary>
        public ExtentDescriptor[] DataExtents { get; set; } = [];

        /// <summary>
        /// First extent record of the resource fork (filRExtRec)
        /// </summary>
        public ExtentDescriptor[] ResourceExtents { get; set; } = [];

        /// <summary>
        /// Reserved (filResrv)
        /// </summary>
        public uint Reserved2 { get; set; }
    }
}
