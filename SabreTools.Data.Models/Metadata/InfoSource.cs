using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#endif

namespace SabreTools.Data.Models.Metadata
{
#if NET20 || NET35 || NET40 || NET452
    [JsonObject("infosource")]
#endif
    [XmlRoot("infosource")]
    public class InfoSource
    {
        public string[]? Source { get; set; }
    }
}
