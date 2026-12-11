#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.STFS
{
    /// <summary>
    /// STFS Volume Descriptor, differs for STFS and SVOD packages
    /// </summary>
    /// <see href="https://free60.org/System-Software/Formats/STFS/"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(STFSDescriptor))]
    [JsonDerivedType(typeof(SVODDescriptor))]
#endif
    public abstract class VolumeDescriptor { }
}
