#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Nitro
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<Unitcode>))]
#endif
    public enum Unitcode : byte
    {
        NDS = 0x00,

        NDSPlusDSi = 0x02,

        DSi = 0x03,
    }
}
