using System.Collections.Generic;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.VDF
{
#if NET20 || NET35 || NET40 || NET452
    [JsonObject]
#else
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
#endif
    public class Chunkstore : Dictionary<long, long> { }
}
