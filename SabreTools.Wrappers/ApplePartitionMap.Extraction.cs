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
        /// The files of the HFS volume in every Apple_HFS partition are extracted to a directory named after the
        /// volume, or after the volume and the number of the partition in the map if the name is empty or already used
        /// </remarks>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            List<string> directoryNames = [];

            bool succeeded = true;
            for (int i = 0; i < Entries.Length; i++)
            {
                var entry = Entries[i];
                if (entry.GetPartitionType() != Constants.HFSType)
                    continue;

                var volume = GetHFSVolume(entry);
                if (volume is null)
                {
                    if (includeDebug) Console.WriteLine($"Partition {i + 1} holds no HFS volume that can be read");

                    succeeded = false;
                    continue;
                }

                string directoryName = ISO9660.GetSafeName(volume.VolumeName);
                if (directoryName.Length == 0 || directoryNames.Contains(directoryName))
                    directoryName = $"{directoryName} ({i + 1})".TrimStart();

                directoryNames.Add(directoryName);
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
            // The partition ends with the data if it is cut off
            long offset = entry.PartitionStart * BlockSize;
            long length = entry.PartitionBlockCount * BlockSize;
            if (offset >= _dataSource.Length)
                return null;
            if (length > _dataSource.Length - offset)
                length = _dataSource.Length - offset;

            var volume = HFS.Create(new ReadOnlyViewStream(_dataSource, offset, length));
            if (volume is not null)
                volume.NameEncoding = NameEncoding;

            return volume;
        }
    }
}
