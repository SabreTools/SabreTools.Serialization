using System.Runtime.InteropServices;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.CHD
{
    /// <see href="https://github.com/mamedev/mame/blob/master/src/lib/util/chd.h"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(HeaderV1))]
    [JsonDerivedType(typeof(HeaderV2))]
    [JsonDerivedType(typeof(HeaderV3))]
    [JsonDerivedType(typeof(HeaderV4))]
    [JsonDerivedType(typeof(HeaderV5))]
#endif
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public abstract class Header
    {
        /// <summary>
        /// 'MComprHD'
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)]
        public string Tag = string.Empty;

        /// <summary>
        /// Length of header (including tag and length fields)
        /// </summary>
        public uint Length;

        /// <summary>
        /// Drive format version
        /// </summary>
        public uint Version;
    }
}
