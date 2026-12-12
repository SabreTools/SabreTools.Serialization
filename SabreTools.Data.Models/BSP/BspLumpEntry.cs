using System.Runtime.InteropServices;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.BSP
{
    /// <see href="https://github.com/RavuAlHemio/hllib/blob/master/HLLib/BSPFile.h"/>
    /// <see href="https://developer.valvesoftware.com/wiki/BSP_(GoldSrc)"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(VbspLumpEntry))]
#endif
    [StructLayout(LayoutKind.Sequential)]
    public class BspLumpEntry
    {
        /// <summary>
        /// File offset to data
        /// </summary>
        public int Offset;

        /// <summary>
        /// Length of data
        /// </summary>
        public int Length;
    }
}
