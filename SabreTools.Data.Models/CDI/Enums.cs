using System;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.CDI
{
    /// <summary>
    /// Flags of a directory record
    /// </summary>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<FileFlags>))]
#endif
    public enum FileFlags : byte
    {
        /// <summary>
        /// The file is hidden
        /// </summary>
        HIDDEN = 0x01,

        /// <summary>
        /// Mask for bits that are reserved
        /// </summary>
        RESERVED_MASK = 0xFE,
    }

    /// <summary>
    /// Type and access permissions of a file
    /// </summary>
    /// <see href="http://www.icdia.co.uk/docs/funcspec.html"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<FileAttributeFlags>))]
#endif
    public enum FileAttributeFlags : ushort
    {
        /// <summary>
        /// The owner may read the file
        /// </summary>
        OWNER_READ = 0x0001,

        /// <summary>
        /// The owner may execute the file
        /// </summary>
        OWNER_EXECUTE = 0x0004,

        /// <summary>
        /// Users of the group of the owner may read the file
        /// </summary>
        GROUP_READ = 0x0010,

        /// <summary>
        /// Users of the group of the owner may execute the file
        /// </summary>
        GROUP_EXECUTE = 0x0040,

        /// <summary>
        /// All users may read the file
        /// </summary>
        WORLD_READ = 0x0100,

        /// <summary>
        /// All users may execute the file
        /// </summary>
        WORLD_EXECUTE = 0x0400,

        /// <summary>
        /// The file is recorded in the sectors of an audio track
        /// </summary>
        CDDA = 0x4000,

        /// <summary>
        /// The file is a directory
        /// </summary>
        DIRECTORY = 0x8000,

        /// <summary>
        /// Mask for bits that are reserved
        /// </summary>
        RESERVED_MASK = 0x3AAA,
    }
}
