using System.Collections.Generic;

namespace SabreTools.Data.Models.CDI
{
    /// <summary>
    /// CD-i file system, the structure of a CD-i disc that is not an ISO9660 volume
    /// </summary>
    /// <remarks>Follows the layout of ISO9660, but numbers are only recorded in big-endian byte order</remarks>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    public sealed class Volume
    {
        /// <summary>
        /// System Area, the 16 blocks in front of the disc label, 2048 bytes of each
        /// </summary>
        /// <remarks>Message sectors, which do not hold data of the file system</remarks>
        public byte[] SystemArea { get; set; } = [];

        /// <summary>
        /// Disc label, which starts at block 16
        /// </summary>
        /// <remarks>
        /// At least one <see cref="FileStructureVolumeDescriptor"/>, followed by at least one <see cref="ISO9660.VolumeDescriptorSetTerminator"/>
        /// A record with a reserved type is a <see cref="ISO9660.GenericVolumeDescriptor"/>
        /// </remarks>
        public ISO9660.VolumeDescriptor[] DiscLabel { get; set; } = [];

        /// <summary>
        /// Path table of each File Structure Volume Descriptor, in the order of the disc label
        /// </summary>
        /// <remarks>One record for each directory, the first one is the root directory</remarks>
        public ISO9660.PathTableRecord[][] PathTables { get; set; } = [];

        /// <summary>
        /// Map of block numbers and the blocks of the directory that starts at that block
        /// </summary>
        public Dictionary<uint, DirectoryBlock[]> Directories { get; set; } = [];
    }
}
