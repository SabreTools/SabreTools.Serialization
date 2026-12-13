#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.InstallShieldArchiveV3
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<Attributes>))]
#endif
    public enum Attributes : byte
    {
        READONLY = 0x01,
        HIDDEN = 0x02,
        SYSTEM = 0x04,
        UNCOMPRESSED = 0x10,
        ARCHIVE = 0x20,
    }
}
