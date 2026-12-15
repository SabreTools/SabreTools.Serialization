using System.Collections.Generic;
using SabreTools.Data.Models.HFSPlus;
using ForkType = SabreTools.Data.Models.HFS.ForkType;

namespace SabreTools.Data.Extensions
{
    public static class HFSPlusExtensions
    {
        /// <summary>
        /// Get the leaf records of the catalog file
        /// </summary>
        /// <param name="volume">Volume with the leaf nodes of the catalog file</param>
        /// <returns>Leaf records in key order, without those of leaf nodes whose records cannot be read</returns>
        public static CatalogRecord[] GetCatalogRecords(this Volume volume)
        {
            List<CatalogRecord> records = [];
            foreach (var node in volume.CatalogLeafNodes)
            {
                if (node is not CatalogLeafNode leafNode)
                    continue;

                foreach (var record in leafNode.Records)
                {
                    records.Add(record);
                }
            }

            return [.. records];
        }

        /// <summary>
        /// Get the leaf records of the extents overflow file
        /// </summary>
        /// <param name="volume">Volume with the leaf nodes of the extents overflow file</param>
        /// <returns>Leaf records in key order, without those of leaf nodes whose records cannot be read</returns>
        public static ExtentsRecord[] GetExtentsRecords(this Volume volume)
        {
            List<ExtentsRecord> records = [];
            foreach (var node in volume.ExtentsLeafNodes)
            {
                if (node is not ExtentsLeafNode leafNode)
                    continue;

                foreach (var record in leafNode.Records)
                {
                    records.Add(record);
                }
            }

            return [.. records];
        }

        /// <summary>
        /// Get all extents of a fork, from its first extent record and its records in the extents overflow file
        /// </summary>
        /// <param name="volume">Volume with the leaf nodes of the extents overflow file</param>
        /// <param name="fileId">Catalog node ID of the file</param>
        /// <param name="forkType">Type of the fork</param>
        /// <param name="firstExtents">First extent record of the fork, from its catalog record or the volume header</param>
        /// <returns>Extents of the fork in the order of the fork, up to a record that does not follow the extents before it</returns>
        public static ExtentDescriptor[] GetForkExtents(this Volume volume, uint fileId, ForkType forkType, ExtentDescriptor[] firstExtents)
        {
            var extents = new List<ExtentDescriptor>(firstExtents);

            // The leaf records are in key order, and the records of one fork in the order of their start block
            foreach (var record in volume.GetExtentsRecords())
            {
                if (record.FileID != fileId || record.ForkType != forkType)
                    continue;

                // A record that does not start after the extents so far follows a record that is not read
                if (record.StartBlock != GetBlockCount(extents))
                    break;

                extents.AddRange(record.Extents);
            }

            return [.. extents];
        }

        /// <summary>
        /// Get the offset in the data of an offset in a fork
        /// </summary>
        /// <param name="volume">Volume that holds the fork</param>
        /// <param name="extents">Extents of the fork</param>
        /// <param name="forkOffset">Offset in the fork</param>
        /// <param name="available">Number of bytes from the offset to the end of its extent</param>
        /// <returns>Offset from the start of the data, -1 if the offset is beyond the extents</returns>
        /// <remarks>Allocation block 0 starts at the start of the volume</remarks>
        public static long GetDataOffset(this Volume volume, ExtentDescriptor[] extents, long forkOffset, out long available)
        {
            long blockSize = volume.VolumeHeader.BlockSize;

            foreach (var extent in extents)
            {
                long extentLength = extent.BlockCount * blockSize;
                if (forkOffset < extentLength)
                {
                    available = extentLength - forkOffset;
                    return volume.VolumeOffset + (extent.StartBlock * blockSize) + forkOffset;
                }

                forkOffset -= extentLength;
            }

            available = 0;
            return -1;
        }

        /// <summary>
        /// Get the number of allocation blocks in extents
        /// </summary>
        /// <param name="extents">Extents to count the allocation blocks of</param>
        /// <returns>Sum of the block counts of the extents</returns>
        private static long GetBlockCount(List<ExtentDescriptor> extents)
        {
            long blockCount = 0;
            foreach (var extent in extents)
            {
                blockCount += extent.BlockCount;
            }

            return blockCount;
        }
    }
}
