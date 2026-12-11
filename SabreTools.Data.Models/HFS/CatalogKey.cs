namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Key of a catalog record (CatKeyRec)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
    public sealed class CatalogKey
    {
        /// <summary>
        /// Length of the key after this byte (ckrKeyLen)
        /// </summary>
        public byte KeyLength { get; set; }

        /// <summary>
        /// Reserved (ckrResrv1)
        /// </summary>
        public byte Reserved { get; set; }

        /// <summary>
        /// Directory ID of the parent directory (ckrParID)
        /// </summary>
        public uint ParentID { get; set; }

        /// <summary>
        /// Name of the file or directory without its length byte (ckrCName), empty for thread records
        /// </summary>
        public byte[] Name { get; set; } = [];

        /// <summary>
        /// Bytes after the name up to the record data, the rest of the key and the pad byte to an even offset
        /// </summary>
        public byte[] Padding { get; set; } = [];
    }
}
