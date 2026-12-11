#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.SGA
{
    /// <see href="https://github.com/RavuAlHemio/hllib/blob/master/HLLib/SGAFile.h"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(File4))]
    [JsonDerivedType(typeof(File6))]
    [JsonDerivedType(typeof(File7))]
#endif
    public abstract class File
    {
        public uint NameOffset { get; set; }

        public string Name { get; set; } = string.Empty;

        public uint Offset { get; set; }

        public uint SizeOnDisk { get; set; }

        public uint Size { get; set; }

        public uint TimeModified { get; set; }

        public byte Dummy0 { get; set; }

        public byte Type { get; set; }
    }
}
