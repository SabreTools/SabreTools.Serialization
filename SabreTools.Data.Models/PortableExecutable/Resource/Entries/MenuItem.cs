using System.Runtime.InteropServices;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.PortableExecutable.Resource.Entries
{
    /// <summary>
    /// Common base class for menu item types
    /// </summary>
    /// <see href="https://learn.microsoft.com/en-us/windows/win32/menurc/normalmenuitem"/>
    /// <see href="https://learn.microsoft.com/en-us/windows/win32/menurc/popupmenuitem"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(MenuItemExtended))]
    [JsonDerivedType(typeof(NormalMenuItem))]
    [JsonDerivedType(typeof(PopupMenuItem))]
#endif
    [StructLayout(LayoutKind.Sequential)]
    public abstract class MenuItem { }
}
