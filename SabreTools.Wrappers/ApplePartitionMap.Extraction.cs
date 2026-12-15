using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.IO;

namespace SabreTools.Wrappers
{
    public partial class ApplePartitionMap : IExtractable
    {
        /// <inheritdoc/>
        /// <remarks>
        /// The files of the HFS Plus or HFS volume in every Apple_HFS or Apple_HFSX partition are extracted to a
        /// directory named after the volume, or after the volume and the number of the partition in the map if the name
        /// is empty or already used. The files of an HFS volume with an embedded HFS Plus volume, an HFS wrapper, are
        /// extracted to a directory of the same name followed by " (HFS wrapper)".
        /// </remarks>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            List<string> directoryNames = [];

            bool succeeded = true;
            for (int i = 0; i < Entries.Length; i++)
            {
                var entry = Entries[i];
                if (!IsHFSPartition(entry))
                    continue;

                var plusVolume = GetHFSPlusVolume(entry);
                if (plusVolume is not null)
                {
                    string plusDirectory = GetDirectoryName(plusVolume.VolumeName, i, directoryNames);
                    succeeded &= plusVolume.Extract(Path.Combine(outputDirectory, plusDirectory), includeDebug);
                    continue;
                }

                var volume = GetHFSVolume(entry);
                if (volume is null)
                {
                    if (includeDebug) Console.WriteLine($"Partition {i + 1} holds no HFS Plus or HFS volume that can be read");

                    succeeded = false;
                    continue;
                }

                string directoryName = GetDirectoryName(volume.VolumeName, i, directoryNames);
                var embeddedVolume = volume.GetEmbeddedVolume();
                if (embeddedVolume is not null)
                    succeeded &= volume.ExtractWrapper(embeddedVolume, outputDirectory, directoryName, includeDebug);
                else
                    succeeded &= volume.Extract(Path.Combine(outputDirectory, directoryName), includeDebug);
            }

            return succeeded;
        }

        /// <summary>
        /// Get the HFS volume in a partition
        /// </summary>
        /// <param name="entry">Partition map entry of the partition</param>
        /// <returns>HFS volume on success, null if the partition holds no HFS volume that can be read</returns>
        /// <remarks>The names in the volume are read with <see cref="NameEncoding"/></remarks>
        public HFS? GetHFSVolume(PartitionMapEntry entry)
        {
            var volume = HFS.Create(GetPartitionStream(entry));
            if (volume is not null)
                volume.NameEncoding = NameEncoding;

            return volume;
        }

        /// <summary>
        /// Get the HFS Plus or HFSX volume in a partition
        /// </summary>
        /// <param name="entry">Partition map entry of the partition</param>
        /// <returns>HFS Plus or HFSX volume on success, null if the partition holds none that can be read</returns>
        /// <remarks>An HFS Plus volume that is embedded in an HFS volume is read with <see cref="HFS.GetEmbeddedVolume"/></remarks>
        public HFSPlus? GetHFSPlusVolume(PartitionMapEntry entry) => HFSPlus.Create(GetPartitionStream(entry));

        #region Helpers

        /// <summary>
        /// Get the name of the directory for the files of a volume
        /// </summary>
        /// <param name="volumeName">Name of the volume</param>
        /// <param name="index">Index of the partition in the map</param>
        /// <param name="directoryNames">Names of the directories of the volumes before, this name is added</param>
        /// <returns>Name of the volume, with the number of the partition if the name is empty or already used</returns>
        private static string GetDirectoryName(string volumeName, int index, List<string> directoryNames)
        {
            string directoryName = ISO9660.GetSafeName(volumeName);
            if (directoryName.Length == 0 || directoryNames.Contains(directoryName))
                directoryName = $"{directoryName} ({index + 1})".TrimStart();

            directoryNames.Add(directoryName);
            return directoryName;
        }

        /// <summary>
        /// Get the data of a partition
        /// </summary>
        /// <param name="entry">Partition map entry of the partition</param>
        /// <returns>Data of the partition, null if it starts beyond the data</returns>
        private Stream? GetPartitionStream(PartitionMapEntry entry)
        {
            // The partition ends with the data if it is cut off
            long offset = entry.PartitionStart * BlockSize;
            long length = entry.PartitionBlockCount * BlockSize;
            if (offset >= _dataSource.Length)
                return null;
            if (length > _dataSource.Length - offset)
                length = _dataSource.Length - offset;

            return new ReadOnlyViewStream(_dataSource, offset, length);
        }

        /// <summary>
        /// Check if a partition can hold an HFS, HFS Plus or HFSX volume
        /// </summary>
        /// <param name="entry">Partition map entry of the partition</param>
        /// <returns>True for the partition types Apple_HFS and Apple_HFSX, false otherwise</returns>
        private static bool IsHFSPartition(PartitionMapEntry entry)
        {
            string type = entry.GetPartitionType();
            return type == Constants.HFSType || type == Constants.HFSXType;
        }

        #endregion
    }
}
