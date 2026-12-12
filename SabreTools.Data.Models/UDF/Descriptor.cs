#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.UDF
{
    /// <summary>
    /// Abstract UDF tagged descriptor, all start with a Descriptor Tag
    /// </summary>
    /// <see href="https://ecma-international.org/wp-content/uploads/ECMA-167_3rd_edition_june_1997.pdf"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AllocationExtentDescriptor))]
    [JsonDerivedType(typeof(AnchorVolumeDescriptorPointer))]
    [JsonDerivedType(typeof(ExtendedFileEntry))]
    [JsonDerivedType(typeof(FileEntry))]
    [JsonDerivedType(typeof(FileIdentifierDescriptor))]
    [JsonDerivedType(typeof(FileSetDescriptor))]
    [JsonDerivedType(typeof(GenericDescriptor))]
    [JsonDerivedType(typeof(LogicalVolumeDescriptor))]
    [JsonDerivedType(typeof(PartitionDescriptor))]
    [JsonDerivedType(typeof(PrimaryVolumeDescriptor))]
    [JsonDerivedType(typeof(SparingTable))]
    [JsonDerivedType(typeof(VolumeDescriptorPointer))]
#endif
    public abstract class Descriptor
    {
        /// <summary>
        /// Descriptor tag
        /// </summary>
        public DescriptorTag DescriptorTag { get; set; } = new();
    }
}
