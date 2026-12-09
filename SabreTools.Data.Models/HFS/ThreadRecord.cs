namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Catalog directory thread record (cdrThdRec) or file thread record (cdrFThdRec), 46 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
    public sealed class ThreadRecord : CatalogRecord
    {
        /// <summary>
        /// Reserved (thdResrv / fthdResrv), 8 bytes
        /// </summary>
        public byte[] Reserved2 { get; set; } = new byte[8];

        /// <summary>
        /// Directory ID of the parent directory (thdParID / fthdParID)
        /// </summary>
        public uint ParentID { get; set; }

        /// <summary>
        /// Name of the directory or file (thdCName / fthdCName), a length byte and up to 31 characters, 32 bytes
        /// </summary>
        public byte[] Name { get; set; } = new byte[32];
    }
}
