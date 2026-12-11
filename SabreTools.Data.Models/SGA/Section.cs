#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.SGA
{
    /// <see href="https://github.com/RavuAlHemio/hllib/blob/master/HLLib/SGAFile.h"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Section4))]
    [JsonDerivedType(typeof(Section5))]
#endif
    public abstract class Section
    {
        public string Alias { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
    }

    /// <see href="https://github.com/RavuAlHemio/hllib/blob/master/HLLib/SGAFile.h"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(Section4))]
    [JsonDerivedType(typeof(Section5))]
#endif
    public abstract class Section<TNumeric> : Section where TNumeric : notnull
    {
        public TNumeric? FolderStartIndex { get; set; }

        public TNumeric? FolderEndIndex { get; set; }

        public TNumeric? FileStartIndex { get; set; }

        public TNumeric? FileEndIndex { get; set; }

        public TNumeric? FolderRootIndex { get; set; }
    }
}
