#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.STFS
{
    /// <summary>
    /// STFS Optional header present in STFS packages for installers
    /// Original research, field not mentioned on free60 wiki
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(InstallerCacheHeader))]
    [JsonDerivedType(typeof(InstallerUpdateHeader))]
#endif
    public class InstallerHeader
    {
        /// <summary>
        /// String indicating type of installer
        /// See Constants.InstallerType*
        /// </summary>
        /// <remarks>4 bytes, ASCII</remarks>
        public byte[] InstallerType { get; set; } = new byte[4];
    }
}
