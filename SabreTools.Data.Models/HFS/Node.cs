#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// B*-tree node other than the header node
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(CatalogLeafNode))]
    [JsonDerivedType(typeof(ExtentsLeafNode))]
    [JsonDerivedType(typeof(GenericNode))]
    [JsonDerivedType(typeof(HFSPlus.CatalogLeafNode))]
    [JsonDerivedType(typeof(HFSPlus.ExtentsLeafNode))]
#endif
    public abstract class Node
    {
        /// <summary>
        /// Node descriptor
        /// </summary>
        public NodeDescriptor Descriptor { get; set; } = new();

        /// <summary>
        /// Offsets of the records and of the free space, in record order
        /// </summary>
        /// <remarks>Stored from the end of the node backwards, empty if they do not fit in the node</remarks>
        public ushort[] RecordOffsets { get; set; } = [];
    }
}
