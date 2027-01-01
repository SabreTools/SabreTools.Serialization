namespace SabreTools.Data.Models.CDI
{
    /// <summary>
    /// Directory record, describes one file or directory
    /// </summary>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    public sealed class DirectoryRecord
    {
        /// <summary>
        /// Number of bytes in this record
        /// </summary>
        public byte RecordLength { get; set; }

        /// <summary>
        /// Number of blocks of the extended attribute record at the start of the file
        /// </summary>
        public byte ExtendedAttributeRecordLength { get; set; }

        /// <summary>
        /// 4 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeFileBlockAddress { get; set; } = new byte[4];

        /// <summary>
        /// First block of the file
        /// </summary>
        public uint FileBlockAddress { get; set; }

        /// <summary>
        /// 4 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeFileSize { get; set; } = new byte[4];

        /// <summary>
        /// Number of bytes in the file
        /// </summary>
        /// <remarks>A Form 2 sector counts as 2048 bytes, although it holds 2324 bytes</remarks>
        public uint FileSize { get; set; }

        /// <summary>
        /// Date and time the file was created or last modified
        /// </summary>
        /// <remarks>There is no time zone offset, TimezoneOffset is the reserved byte that follows the date</remarks>
        public ISO9660.DirectoryRecordDateTime CreationDateTime { get; set; } = new();

        /// <summary>
        /// Flags of the file
        /// </summary>
        public FileFlags FileFlags { get; set; }

        /// <summary>
        /// First number of the interleave ratio, for the sectors that belong to the file
        /// </summary>
        /// <remarks>0 if the file is not interleaved</remarks>
        public byte FileUnitSize { get; set; }

        /// <summary>
        /// Second number of the interleave ratio, for the sectors that do not belong to the file
        /// </summary>
        /// <remarks>0 if the file is not interleaved</remarks>
        public byte InterleaveGapSize { get; set; }

        /// <summary>
        /// 2 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeAlbumSetSequenceNumber { get; set; } = new byte[2];

        /// <summary>
        /// Number of the disc in the album that contains the file
        /// </summary>
        /// <remarks>0 if the file is on this disc</remarks>
        public ushort AlbumSetSequenceNumber { get; set; }

        /// <summary>
        /// Number of bytes in the file name
        /// </summary>
        public byte FileNameSize { get; set; }

        /// <summary>
        /// Name of the file or directory
        /// </summary>
        /// <remarks>
        /// A single 0x00 for the directory itself, a single 0x01 for its parent directory
        /// In the root directory, the second record can be a copy of the first one, with 0x00
        /// </remarks>
        public byte[] FileName { get; set; } = [];

        /// <summary>
        /// 1 padding byte, only present if the size of the name is even
        /// </summary>
        public byte? PaddingByte { get; set; }

        /// <summary>
        /// Group ID of the owner of the file
        /// </summary>
        public ushort OwnerGroupID { get; set; }

        /// <summary>
        /// User ID of the owner of the file
        /// </summary>
        public ushort OwnerUserID { get; set; }

        /// <summary>
        /// Type and access permissions of the file
        /// </summary>
        public FileAttributeFlags Attributes { get; set; }

        /// <summary>
        /// 2 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeFileNumber { get; set; } = new byte[2];

        /// <summary>
        /// File number in the subheader of the sectors that belong to the file
        /// </summary>
        public byte FileNumber { get; set; }

        /// <summary>
        /// Reserved bytes up to the end of the record
        /// </summary>
        /// <remarks>The specification has 1 byte here</remarks>
        public byte[] ReservedAfterFileNumber { get; set; } = [];
    }
}
