using System.Text;
using SabreTools.Data.Models.ISO9660;
using SabreTools.Numerics;

namespace SabreTools.Data.Extensions
{
    public static class ISO9660Extensions
    {
        /// <summary>
        /// Get the encoding of the names and identifiers recorded under a volume descriptor
        /// </summary>
        /// <param name="vd">Volume descriptor to check</param>
        /// <param name="fallback">Encoding to use for single-byte names and identifiers</param>
        /// <returns>Big-endian UTF-16 for UCS-2 names and identifiers, the fallback encoding otherwise</returns>
        /// <remarks>
        /// Only the three Joliet escape sequences (UCS-2 level 1, 2 and 3) are mapped to an encoding.
        /// For a supplementary or enhanced volume descriptor with other or zeroed escape sequences,
        /// the identifiers and the descriptor version tell UCS-2 from single-byte identifiers.
        /// </remarks>
        public static Encoding GetEncoding(this VolumeDescriptor vd, Encoding fallback)
        {
            // Only supplementary and enhanced volume descriptors record UCS-2 identifiers
            if (vd is not SupplementaryVolumeDescriptor svd)
                return fallback;

            // A Joliet escape sequence designates UCS-2
            if (HasJolietEscapeSequence(svd))
                return Encoding.BigEndianUnicode;

            // TODO: Better encoding detection (EscapeSequences)
            // Other or zeroed escape sequences designate UCS-2 unless the identifiers are single-byte
            return IsSingleByte(svd) ? fallback : Encoding.BigEndianUnicode;
        }

        /// <summary>
        /// Get the logical block size from a sector length
        /// </summary>
        /// <param name="vd">Volume descriptor containing block information</param>
        /// <param name="sectorLength">Defined sector length</param>
        /// <returns>Size of a logical block</returns>
        public static short GetLogicalBlockSize(this VolumeDescriptor vd, short sectorLength)
        {
            BothInt16 blockSize;
            if (vd is PrimaryVolumeDescriptor pvd)
                blockSize = pvd.LogicalBlockSize;
            else if (vd is SupplementaryVolumeDescriptor svd)
                blockSize = svd.LogicalBlockSize;
            else if (vd is HighSierraPrimaryVolumeDescriptor hspvd)
                blockSize = hspvd.LogicalBlockSize;
            else
                return sectorLength;

            // If the block size is inconsistent
            if (!blockSize.IsValid)
            {
                bool leValid = BlockSizeValid(blockSize.LittleEndian, sectorLength);
                bool beValid = BlockSizeValid(blockSize.BigEndian, sectorLength);

                if (leValid && !beValid)
                    blockSize = blockSize.LittleEndian;
                else if (beValid && !leValid)
                    blockSize = blockSize.BigEndian;
                else
                    return sectorLength;
            }

            // Validate logical block size
            if (!BlockSizeValid(blockSize, sectorLength))
                blockSize = sectorLength;

            return blockSize;
        }

        /// <summary>
        /// Indicates if a directory record describes a CD-DA file
        /// </summary>
        /// <param name="dr">Directory record to check</param>
        /// <returns>True if the CD-ROM XA system use information marks the file as CD-DA, false otherwise</returns>
        /// <remarks>
        /// The CD-ROM XA system use information is the first 14 bytes of the System Use field,
        /// with the signature "XA" at bytes 6 and 7 and the big-endian attributes at bytes 4 and 5.
        /// Attribute bit 14 marks a file whose sectors are CD-DA audio sectors.
        /// </remarks>
        public static bool IsCDDA(this DirectoryRecord dr)
        {
            byte[] systemUse = dr.SystemUse;
            if (systemUse.Length < 14 || systemUse[6] != 'X' || systemUse[7] != 'A')
                return false;

            return (systemUse[4] & 0x40) != 0;
        }

        /// <summary>
        /// Indicates if a block size is valid
        /// </summary>
        /// <param name="blockSize">Block length to check</param>
        /// <param name="sectorLength">Defined sector length</param>
        /// <returns>True if the block length is valid, false otherwise</returns>
        private static bool BlockSizeValid(short blockSize, short sectorLength)
            => blockSize >= 512 && blockSize <= sectorLength && (blockSize & (blockSize - 1)) == 0;

        /// <summary>
        /// Indicates if the escape sequences of a supplementary volume descriptor start with a Joliet escape sequence
        /// </summary>
        /// <param name="svd">Supplementary volume descriptor to check</param>
        /// <returns>True if the escape sequences start with a Joliet escape sequence, false otherwise</returns>
        /// <remarks>
        /// Constants.JolietEscapeSequences lists the three Joliet escape sequences (UCS-2 level 1, 2 and 3) one after the other.
        /// </remarks>
        private static bool HasJolietEscapeSequence(SupplementaryVolumeDescriptor svd)
        {
            if (svd.EscapeSequences.Length < 3)
                return false;

            for (int i = 0; i < 9; i += 3)
            {
                if (svd.EscapeSequences[0] == Constants.JolietEscapeSequences[i]
                    && svd.EscapeSequences[1] == Constants.JolietEscapeSequences[i + 1]
                    && svd.EscapeSequences[2] == Constants.JolietEscapeSequences[i + 2])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Indicates if a supplementary volume descriptor without a Joliet escape sequence records single-byte identifiers
        /// </summary>
        /// <param name="svd">Supplementary volume descriptor to check</param>
        /// <returns>True if the identifiers or the descriptor version show single-byte identifiers, false otherwise</returns>
        /// <remarks>
        /// Each pair of bytes at an even offset of the system, volume, volume set, publisher, data preparer and application identifiers is one UCS-2 character.
        /// A 00 byte followed by a non-zero byte is a UCS-2 character from U+0001 to U+00FF, such as the UCS-2 space 00 20 that pads Joliet identifiers.
        /// Two 20 bytes are two single-byte spaces, as in the padding of single-byte identifiers, and U+2020 in UCS-2.
        /// The enhanced volume descriptors (version 2) that genisoimage and xorriso write record single-byte identifiers.
        /// </remarks>
        private static bool IsSingleByte(SupplementaryVolumeDescriptor svd)
        {
            byte[][] identifiers =
            [
                svd.SystemIdentifier,
                svd.VolumeIdentifier,
                svd.VolumeSetIdentifier,
                svd.PublisherIdentifier,
                svd.DataPreparerIdentifier,
                svd.ApplicationIdentifier,
            ];

            bool spaces = false;
            foreach (byte[] identifier in identifiers)
            {
                for (int i = 0; i + 1 < identifier.Length; i += 2)
                {
                    // A UCS-2 character from U+0001 to U+00FF
                    if (identifier[i] == 0x00 && identifier[i + 1] != 0x00)
                        return false;

                    // Two single-byte spaces
                    if (identifier[i] == Constants.Filler && identifier[i + 1] == Constants.Filler)
                        spaces = true;
                }
            }

            return spaces || svd.Version == 2;
        }
    }
}
