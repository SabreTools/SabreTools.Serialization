using System;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Type of a catalog record (cdrType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<CatalogRecordType>))]
#endif
    public enum CatalogRecordType : byte
    {
        /// <summary>
        /// Directory record (cdrDirRec)
        /// </summary>
        DIRECTORY = 1,

        /// <summary>
        /// File record (cdrFilRec)
        /// </summary>
        FILE = 2,

        /// <summary>
        /// Directory thread record (cdrThdRec)
        /// </summary>
        DIRECTORY_THREAD = 3,

        /// <summary>
        /// File thread record (cdrFThdRec)
        /// </summary>
        FILE_THREAD = 4,
    }

    /// <summary>
    /// Fork of an extents overflow key (xkrFkType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-106.html"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<ForkType>))]
#endif
    public enum ForkType : byte
    {
        /// <summary>
        /// Data fork
        /// </summary>
        DATA = 0x00,

        /// <summary>
        /// Resource fork
        /// </summary>
        RESOURCE = 0xFF,
    }

    /// <summary>
    /// Type of a B*-tree node (ndType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<NodeType>))]
#endif
    public enum NodeType : sbyte
    {
        /// <summary>
        /// Leaf node (ndLeafNode)
        /// </summary>
        LEAF = -1,

        /// <summary>
        /// Index node (ndIndxNode)
        /// </summary>
        INDEX = 0,

        /// <summary>
        /// Header node (ndHdrNode)
        /// </summary>
        HEADER = 1,

        /// <summary>
        /// Map node (ndMapNode)
        /// </summary>
        MAP = 2,
    }

    /// <summary>
    /// Finder flags (fdFlags, frFlags)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Toolbox/Toolbox-464.html"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<FinderFlags>))]
#endif
    public enum FinderFlags : ushort
    {
        /// <summary>
        /// No flags
        /// </summary>
        NONE = 0x0000,

        /// <summary>
        /// On the desktop (kIsOnDesk)
        /// </summary>
        IS_ON_DESK = 0x0001,

        /// <summary>
        /// Color coding, 3 bits (kColor)
        /// </summary>
        COLOR = 0x000E,

        /// <summary>
        /// Application that can run more than once (kIsShared)
        /// </summary>
        IS_SHARED = 0x0040,

        /// <summary>
        /// No INIT resources (kHasNoINITs)
        /// </summary>
        HAS_NO_INITS = 0x0080,

        /// <summary>
        /// Known to the Finder (kHasBeenInited)
        /// </summary>
        HAS_BEEN_INITED = 0x0100,

        /// <summary>
        /// Custom icon (kHasCustomIcon)
        /// </summary>
        HAS_CUSTOM_ICON = 0x0400,

        /// <summary>
        /// Stationery pad (kIsStationery)
        /// </summary>
        IS_STATIONERY = 0x0800,

        /// <summary>
        /// Name cannot be changed (kNameLocked)
        /// </summary>
        NAME_LOCKED = 0x1000,

        /// <summary>
        /// Bundle resource (kHasBundle)
        /// </summary>
        HAS_BUNDLE = 0x2000,

        /// <summary>
        /// Invisible (kIsInvisible)
        /// </summary>
        IS_INVISIBLE = 0x4000,

        /// <summary>
        /// Alias file (kIsAlias)
        /// </summary>
        IS_ALIAS = 0x8000,
    }
}
