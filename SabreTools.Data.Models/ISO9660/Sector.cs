#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.ISO9660
{
    /// <summary>
    /// Represents a generic sector for a disc image
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(CDROM.DataSector))]
    [JsonDerivedType(typeof(CDROM.Mode0))]
    [JsonDerivedType(typeof(CDROM.Mode1))]
    [JsonDerivedType(typeof(CDROM.Mode2Form1))]
    [JsonDerivedType(typeof(CDROM.Mode2Form2))]
    [JsonDerivedType(typeof(CDROM.Mode2Formless))]
    [JsonDerivedType(typeof(DataSector))]
#endif
    public abstract class Sector
    {
        // There are no common fields between all sector types
    }
}
