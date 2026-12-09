using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.Text.Extensions;

namespace SabreTools.Data.Extensions
{
    public static class ApplePartitionMapExtensions
    {
        /// <summary>
        /// Get the partition name of a partition map entry
        /// </summary>
        /// <param name="entry">Partition map entry</param>
        /// <returns>Partition name up to the first null byte</returns>
        public static string GetPartitionName(this PartitionMapEntry entry)
        {
            int offset = 0;
            return entry.PartitionName.ReadNullTerminatedAnsiString(ref offset) ?? string.Empty;
        }

        /// <summary>
        /// Get the partition type of a partition map entry
        /// </summary>
        /// <param name="entry">Partition map entry</param>
        /// <returns>Partition type up to the first null byte</returns>
        public static string GetPartitionType(this PartitionMapEntry entry)
        {
            int offset = 0;
            return entry.PartitionType.ReadNullTerminatedAnsiString(ref offset) ?? string.Empty;
        }

        /// <summary>
        /// Get the processor type of a partition map entry
        /// </summary>
        /// <param name="entry">Partition map entry</param>
        /// <returns>Processor type up to the first null byte</returns>
        public static string GetProcessor(this PartitionMapEntry entry)
        {
            int offset = 0;
            return entry.Processor.ReadNullTerminatedAnsiString(ref offset) ?? string.Empty;
        }

        /// <summary>
        /// Get if a partition map entry is the entry of the partition map itself
        /// </summary>
        /// <param name="entry">Partition map entry</param>
        /// <returns>True if the partition type is the one of the partition map in one of the spellings that macOS reads</returns>
        public static bool IsPartitionMap(this PartitionMapEntry entry)
        {
            return entry.GetPartitionType() is Constants.PartitionMapType or Constants.PartitionMapTypeCapitalized or Constants.PartitionMapTypeMisspelled;
        }
    }
}
