#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.SNES
{
    /// <summary>
    /// SNES copier header
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(ProFighterHeader))]
    [JsonDerivedType(typeof(SuperWildCardHeader))]
#endif
    public abstract class Header { }
}
