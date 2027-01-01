namespace SabreTools.Data.Models.CDI
{
    /// <summary>
    /// File Structure Volume Descriptor, the counterpart of the ISO9660 Primary and Supplementary Volume Descriptors
    /// </summary>
    /// <remarks>
    /// The type is 1 in a Standard File Structure Volume Descriptor, and 2 in a Coded Character Set File Structure
    /// Volume Descriptor, which describes the same files with names in another character set
    /// Names are padded with spaces
    /// </remarks>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    public sealed class FileStructureVolumeDescriptor : ISO9660.VolumeDescriptor
    {
        /// <summary>
        /// Flags of the volume
        /// </summary>
        public ISO9660.VolumeFlags VolumeFlags { get; set; }

        /// <summary>
        /// Operating system that may use the reserved fields, "CD-RTOS"
        /// </summary>
        public byte[] SystemIdentifier { get; set; } = new byte[32];

        /// <summary>
        /// Name of the disc
        /// </summary>
        public byte[] VolumeIdentifier { get; set; } = new byte[32];

        /// <summary>
        /// 12 reserved bytes
        /// </summary>
        public byte[] Reserved12Bytes { get; set; } = new byte[12];

        /// <summary>
        /// Number of blocks of the usable portion of the disc
        /// </summary>
        public uint VolumeSpaceSize { get; set; }

        /// <summary>
        /// Escape sequence of the character set of the names, without the ESC character
        /// </summary>
        /// <remarks>All 0x00 in a Standard File Structure Volume Descriptor</remarks>
        public byte[] CodedCharacterSetIdentifier { get; set; } = new byte[32];

        /// <summary>
        /// 2 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeNumberOfVolumes { get; set; } = new byte[2];

        /// <summary>
        /// Number of discs in the album
        /// </summary>
        public ushort NumberOfVolumes { get; set; }

        /// <summary>
        /// 2 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeAlbumSetSequenceNumber { get; set; } = new byte[2];

        /// <summary>
        /// Number of this disc in the album, the first disc is 1
        /// </summary>
        public ushort AlbumSetSequenceNumber { get; set; }

        /// <summary>
        /// 2 reserved bytes
        /// </summary>
        public byte[] ReservedBeforeLogicalBlockSize { get; set; } = new byte[2];

        /// <summary>
        /// Number of bytes in a block
        /// </summary>
        /// <remarks>Always 2048</remarks>
        public ushort LogicalBlockSize { get; set; }

        /// <summary>
        /// 4 reserved bytes
        /// </summary>
        public byte[] ReservedBeforePathTableSize { get; set; } = new byte[4];

        /// <summary>
        /// Number of bytes in the path table
        /// </summary>
        public uint PathTableSize { get; set; }

        /// <summary>
        /// 8 reserved bytes
        /// </summary>
        public byte[] ReservedBeforePathTableAddress { get; set; } = new byte[8];

        /// <summary>
        /// First block of the path table
        /// </summary>
        public uint PathTableAddress { get; set; }

        /// <summary>
        /// 38 reserved bytes
        /// </summary>
        public byte[] Reserved38Bytes { get; set; } = new byte[38];

        /// <summary>
        /// Name of the album this disc belongs to
        /// </summary>
        public byte[] AlbumIdentifier { get; set; } = new byte[128];

        /// <summary>
        /// Name of the publisher
        /// </summary>
        public byte[] PublisherIdentifier { get; set; } = new byte[128];

        /// <summary>
        /// Name of the author of the contents
        /// </summary>
        public byte[] DataPreparerIdentifier { get; set; } = new byte[128];

        /// <summary>
        /// Path of the program that is started from the disc
        /// </summary>
        public byte[] ApplicationIdentifier { get; set; } = new byte[128];

        /// <summary>
        /// Name of a file with a copyright message
        /// </summary>
        /// <remarks>All spaces if there is no such file</remarks>
        public byte[] CopyrightFileName { get; set; } = new byte[32];

        /// <summary>
        /// 5 reserved bytes
        /// </summary>
        public byte[] ReservedAfterCopyrightFileName { get; set; } = new byte[5];

        /// <summary>
        /// Name of a file with an abstract
        /// </summary>
        /// <remarks>All spaces if there is no such file</remarks>
        public byte[] AbstractFileName { get; set; } = new byte[32];

        /// <summary>
        /// 5 reserved bytes
        /// </summary>
        public byte[] ReservedAfterAbstractFileName { get; set; } = new byte[5];

        /// <summary>
        /// Name of a file with bibliographic information
        /// </summary>
        /// <remarks>All spaces if there is no such file</remarks>
        public byte[] BibliographicFileName { get; set; } = new byte[32];

        /// <summary>
        /// 5 reserved bytes
        /// </summary>
        public byte[] ReservedAfterBibliographicFileName { get; set; } = new byte[5];

        /// <summary>
        /// Date and time the disc was mastered
        /// </summary>
        /// <remarks>
        /// All digits are "0" if the date is not used
        /// There is no time zone offset, TimezoneOffset is the reserved byte that follows the date
        /// </remarks>
        public ISO9660.DecDateTime CreationDateTime { get; set; } = new();

        /// <summary>
        /// Date and time the disc was last changed
        /// </summary>
        /// <remarks>
        /// All digits are "0" if the date is not used
        /// There is no time zone offset, TimezoneOffset is the reserved byte that follows the date
        /// </remarks>
        public ISO9660.DecDateTime ModificationDateTime { get; set; } = new();

        /// <summary>
        /// Date and time the disc becomes obsolete
        /// </summary>
        /// <remarks>
        /// All digits are "0" if the date is not used
        /// There is no time zone offset, TimezoneOffset is the reserved byte that follows the date
        /// </remarks>
        public ISO9660.DecDateTime ExpirationDateTime { get; set; } = new();

        /// <summary>
        /// Date and time the disc becomes useful
        /// </summary>
        /// <remarks>
        /// All digits are "0" if the date is not used
        /// There is no time zone offset, TimezoneOffset is the reserved byte that follows the date
        /// </remarks>
        public ISO9660.DecDateTime EffectiveDateTime { get; set; } = new();

        /// <summary>
        /// File structure standard version number
        /// </summary>
        /// <remarks>Always 1</remarks>
        public byte FileStructureVersion { get; set; }

        /// <summary>
        /// 1 reserved byte
        /// </summary>
        public byte ReservedByte { get; set; }

        /// <summary>
        /// 512 bytes for application use
        /// </summary>
        public byte[] ApplicationUse { get; set; } = new byte[512];

        /// <summary>
        /// 653 reserved bytes
        /// </summary>
        public byte[] Reserved653Bytes { get; set; } = new byte[653];
    }
}
