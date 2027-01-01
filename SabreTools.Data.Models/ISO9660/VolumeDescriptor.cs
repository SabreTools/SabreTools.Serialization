#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.ISO9660
{
    /// <summary>
    /// Abstract ISO9660 Volume Descriptor
    /// Each VolumeDescriptor consists of 1 logical sector (usually 2048 bytes)
    /// The first 7 bytes are a fixed header, the remaining bytes are application specific
    /// </summary>
    /// <see href="https://ecma-international.org/wp-content/uploads/ECMA-119_5th_edition_december_2024.pdf"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(BootRecordVolumeDescriptor))]
    [JsonDerivedType(typeof(CDI.FileStructureVolumeDescriptor))]
    [JsonDerivedType(typeof(GenericVolumeDescriptor))]
    [JsonDerivedType(typeof(HighSierraGenericVolumeDescriptor))]
    [JsonDerivedType(typeof(HighSierraPrimaryVolumeDescriptor))]
    [JsonDerivedType(typeof(HighSierraVolumeDescriptorSetTerminator))]
    [JsonDerivedType(typeof(PrimaryVolumeDescriptor))]
    [JsonDerivedType(typeof(SupplementaryVolumeDescriptor))]
    [JsonDerivedType(typeof(VolumeDescriptorSetTerminator))]
    [JsonDerivedType(typeof(VolumePartitionDescriptor))]
#endif
    public abstract class VolumeDescriptor
    {
        /// <summary>
        /// The type of VolumeDescriptor
        /// </summary>
        public VolumeDescriptorType Type { get; set; }

        /// <summary>
        /// 5-byte magic
        /// Set to Constants.StandardIdentifier ("CD001")
        /// On non-ISO9660 CD-i discs, set to Constants.StandardIdentifierCDI ("CD-I ")
        /// On a CD-i prototype disc from 1988, set to Constants.PrototypeIdentifierCDI ("CD_I ")
        /// </summary>
        public byte[] Identifier { get; set; } = new byte[5];

        /// <summary>
        /// The Volume Descriptor version number
        /// 1 for all specific Volume Descriptors other than Enhanced Volume Descriptor
        /// 2 for Enhanced Volume Descriptor (including Joliet)
        /// </summary>
        public byte Version { get; set; }
    }
}
