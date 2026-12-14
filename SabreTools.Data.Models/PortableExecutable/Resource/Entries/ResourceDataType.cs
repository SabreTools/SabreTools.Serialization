#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.PortableExecutable.Resource.Entries
{
    /// <summary>
    /// Generic base class for resource data types
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AcceleratorTable))]
    [JsonDerivedType(typeof(AssemblyManifest))]
    [JsonDerivedType(typeof(DialogBoxResource))]
    [JsonDerivedType(typeof(FontGroupHeader))]
    [JsonDerivedType(typeof(GenericResourceEntry))]
    [JsonDerivedType(typeof(MenuResource))]
    [JsonDerivedType(typeof(MessageResourceData))]
    [JsonDerivedType(typeof(StringTableResource))]
    [JsonDerivedType(typeof(VersionInfo))]
#endif
    public abstract class ResourceDataType { }
}
