#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.WAD3
{
    /// <summary>
    /// qlumpy always align entries to the DWORD (=4 bytes) boundary
    /// (i.e. next integer multiples of 4 offset from start of file)
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Font))]
    [JsonDerivedType(typeof(MipTex))]
    [JsonDerivedType(typeof(QpicImage))]
#endif
    public abstract class FileEntry
    {
        // No shared fields between types
    }
}
