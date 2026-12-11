#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.STFS
{
    /// <summary>
    /// STFS Signature, differs for remotely signed (PIRS/LIVE) and console signed ("CON ") formats
    /// </summary>
    /// <see href="https://free60.org/System-Software/Formats/STFS/"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(ConsoleSignature))]
    [JsonDerivedType(typeof(MicrosoftSignature))]
#endif
    public abstract class Signature { }
}
