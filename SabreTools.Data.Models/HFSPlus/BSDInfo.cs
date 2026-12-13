namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Owner and permissions of a file or folder (HFSPlusBSDInfo), 16 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HFSPlusPermissions"/>
    public sealed class BSDInfo
    {
        /// <summary>
        /// User ID of the owner (ownerID)
        /// </summary>
        public uint OwnerID { get; set; }

        /// <summary>
        /// Group ID (groupID)
        /// </summary>
        public uint GroupID { get; set; }

        /// <summary>
        /// Flags that only the superuser can change (adminFlags)
        /// </summary>
        public byte AdminFlags { get; set; }

        /// <summary>
        /// Flags that the owner can change (ownerFlags)
        /// </summary>
        public byte OwnerFlags { get; set; }

        /// <summary>
        /// Type and permissions of the file or folder, as in the st_mode field of the POSIX stat structure (fileMode)
        /// </summary>
        public ushort FileMode { get; set; }

        /// <summary>
        /// Link reference of a hard link file (iNodeNum), number of hard links to an indirect node file (linkCount),
        /// or device number of a block or character device file (rawDevice), unused otherwise (special)
        /// </summary>
        public uint Special { get; set; }
    }
}
