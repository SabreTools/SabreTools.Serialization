using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Metadata
{
    /// <summary>
    /// Format-agnostic representation of item data
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Adjuster))]
    [JsonDerivedType(typeof(Archive))]
    [JsonDerivedType(typeof(BiosSet))]
    [JsonDerivedType(typeof(Blank))]
    [JsonDerivedType(typeof(Chip))]
    [JsonDerivedType(typeof(ConfLocation))]
    [JsonDerivedType(typeof(ConfSetting))]
    [JsonDerivedType(typeof(Configuration))]
    [JsonDerivedType(typeof(Control))]
    [JsonDerivedType(typeof(DataArea))]
    [JsonDerivedType(typeof(Device))]
    [JsonDerivedType(typeof(DeviceRef))]
    [JsonDerivedType(typeof(DipLocation))]
    [JsonDerivedType(typeof(DipSwitch))]
    [JsonDerivedType(typeof(DipValue))]
    [JsonDerivedType(typeof(Disk))]
    [JsonDerivedType(typeof(DiskArea))]
    [JsonDerivedType(typeof(Display))]
    [JsonDerivedType(typeof(Driver))]
    [JsonDerivedType(typeof(Dump))]
    [JsonDerivedType(typeof(Feature))]
    [JsonDerivedType(typeof(Info))]
    [JsonDerivedType(typeof(Input))]
    [JsonDerivedType(typeof(Media))]
    [JsonDerivedType(typeof(Original))]
    [JsonDerivedType(typeof(Part))]
    [JsonDerivedType(typeof(Port))]
    [JsonDerivedType(typeof(RamOption))]
    [JsonDerivedType(typeof(Release))]
    [JsonDerivedType(typeof(ReleaseDetails))]
    [JsonDerivedType(typeof(Rom))]
    [JsonDerivedType(typeof(Sample))]
    [JsonDerivedType(typeof(Serials))]
    [JsonDerivedType(typeof(SharedFeat))]
    [JsonDerivedType(typeof(Slot))]
    [JsonDerivedType(typeof(SlotOption))]
    [JsonDerivedType(typeof(SoftwareList))]
    [JsonDerivedType(typeof(Sound))]
    [JsonDerivedType(typeof(SourceDetails))]
    [JsonDerivedType(typeof(Video))]
#endif
    public abstract class DatItem
    {
        /// <summary>
        /// Quick accessor to item type
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("itemtype", DefaultValueHandling = DefaultValueHandling.Ignore)]
#else
        [JsonPropertyName("itemtype")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
#endif
        [XmlElement("itemtype")]
        public ItemType ItemType { get; protected set; }
    }
}
