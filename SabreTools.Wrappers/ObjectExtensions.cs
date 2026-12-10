#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER

using System;

namespace SabreTools.Wrappers
{
    /// <summary>
    /// Extensions for generic object types
    /// </summary>
    /// <see href="https://stackoverflow.com/a/72775719"/>
    internal static class ObjectExtensions
    {
        public static TClass ThrowOnNull<TClass>(this TClass? value) where TClass : class
            => value ?? throw new ArgumentNullException(nameof(value));
    }
}

#endif
