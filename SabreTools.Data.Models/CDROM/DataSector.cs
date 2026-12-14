#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.CDROM
{
    /// <summary>
    /// A CD-ROM data sector
    /// </summary>
    /// <see href="https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Mode0))]
    [JsonDerivedType(typeof(Mode1))]
    [JsonDerivedType(typeof(Mode2Form1))]
    [JsonDerivedType(typeof(Mode2Form2))]
    [JsonDerivedType(typeof(Mode2Formless))]
#endif
    public abstract class DataSector : ISO9660.Sector
    {
        /// <summary>
        /// Sync pattern, 12 bytes
        /// </summary>
        public byte[] SyncPattern { get; set; } = new byte[12];

        /// <summary>
        /// Sector Address, 3 bytes
        /// </summary>
        public byte[] Address { get; set; } = new byte[3];

        /// <summary>
        /// CD-ROM mode
        /// </summary>
        public byte Mode { get; set; }
    }
}
