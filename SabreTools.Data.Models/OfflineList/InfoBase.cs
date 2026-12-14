#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif
using System.Xml;
using System.Xml.Serialization;

namespace SabreTools.Data.Models.OfflineList
{

#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Title))]
    [JsonDerivedType(typeof(Location))]
    [JsonDerivedType(typeof(Publisher))]
    [JsonDerivedType(typeof(SourceRom))]
    [JsonDerivedType(typeof(SaveType))]
    [JsonDerivedType(typeof(RomSize))]
    [JsonDerivedType(typeof(ReleaseNumber))]
    [JsonDerivedType(typeof(ImageNumber))]
    [JsonDerivedType(typeof(LanguageNumber))]
    [JsonDerivedType(typeof(Comment))]
    [JsonDerivedType(typeof(RomCRC))]
    [JsonDerivedType(typeof(Im1CRC))]
    [JsonDerivedType(typeof(Im2CRC))]
    [JsonDerivedType(typeof(Languages))]
#endif
    public class InfoBase
    {
        /// <remarks>(true|false) "false"</remarks>
        [XmlAttribute("visible")]
        public string? Visible { get; set; }

        /// <remarks>Boolean</remarks>
        [XmlAttribute("inNamingOption")]
        public string? InNamingOption { get; set; }

        /// <remarks>(true|false) "false"</remarks>
        [XmlAttribute("default")]
        public bool? Default { get; set; }
    }

    [XmlRoot("title")]
    public class Title : InfoBase { }

    [XmlRoot("location")]
    public class Location : InfoBase { }

    [XmlRoot("publisher")]
    public class Publisher : InfoBase { }

    [XmlRoot("sourceRom")]
    public class SourceRom : InfoBase { }

    [XmlRoot("saveType")]
    public class SaveType : InfoBase { }

    [XmlRoot("romSize")]
    public class RomSize : InfoBase { }

    [XmlRoot("releaseNumber")]
    public class ReleaseNumber : InfoBase { }

    [XmlRoot("imageNumber")]
    public class ImageNumber : InfoBase { }

    [XmlRoot("languageNumber")]
    public class LanguageNumber : InfoBase { }

    [XmlRoot("comment")]
    public class Comment : InfoBase { }

    [XmlRoot("romCRC")]
    public class RomCRC : InfoBase { }

    [XmlRoot("im1CRC")]
    public class Im1CRC : InfoBase { }

    [XmlRoot("im2CRC")]
    public class Im2CRC : InfoBase { }

    [XmlRoot("languages")]
    public class Languages : InfoBase { }
}
