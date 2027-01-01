using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.CDI;
using SabreTools.Data.Models.CDROM;
using SabreTools.IO.Extensions;
using SabreTools.Matching;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Wrappers
{
    public partial class CDI : IExtractable
    {
        #region Extraction State

        /// <summary>
        /// List of extracted directories by their first block
        /// </summary>
        private readonly HashSet<uint> _extractedDirectories = [];

        #endregion

        /// <summary>
        /// Source of the volume as raw 2352-byte CD-ROM sectors, if the volume was read from one
        /// </summary>
        /// <remarks>CD-DA files and files with Form 2 sectors are extracted from it, as their sectors hold more than 2048 bytes</remarks>
        protected virtual Stream? RawSectorSource => null;

        /// <inheritdoc/>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            // Clear the extraction state
            _extractedDirectories.Clear();

            // All path tables describe the same files, with names in different character sets
            var pathTable = Array.Find(PathTables, t => t.Length > 0);
            if (pathTable is null)
                return true;

            bool allExtracted = true;

            // The root directory leads to all directories but those that are only recorded in the path table
            // Note: Each directory follows its parent directory, which is numbered from 1 in path table order
            var paths = new string?[pathTable.Length];
            paths[0] = outputDirectory;
            for (int i = 0; i < pathTable.Length; i++)
            {
                int parent = (ushort)pathTable[i].ParentDirectoryNumber - 1;
                if (parent >= 0 && parent < i && paths[parent] is string parentPath)
                    paths[i] = Path.Combine(parentPath, GetFileName(pathTable[i].DirectoryIdentifier));

                if (paths[i] is string path)
                    allExtracted &= ExtractDirectory((uint)pathTable[i].ExtentLocation, path, includeDebug);
            }

            // Report the directories that no other directory leads to
            foreach (var record in pathTable)
            {
                uint blockAddress = (uint)record.ExtentLocation;
                if (!Directories.ContainsKey(blockAddress) || _extractedDirectories.Contains(blockAddress))
                    continue;

                Console.WriteLine($"Directory has no parent directory, cannot extract: {GetFileName(record.DirectoryIdentifier)}");
                allExtracted = false;
            }

            return allExtracted;
        }

        /// <summary>
        /// Extract a directory and all directories below it
        /// </summary>
        /// <param name="blockAddress">First block of the directory</param>
        /// <param name="outputDirectory">Output directory to write to</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all files extracted, false otherwise</returns>
        private bool ExtractDirectory(uint blockAddress, string outputDirectory, bool includeDebug)
        {
            // Each directory is extracted once
            if (!_extractedDirectories.Add(blockAddress))
                return true;

            // Create the directory (even if empty)
            if (includeDebug) Console.WriteLine($"Extracting to directory: {outputDirectory}");

            try
            {
                if (!string.IsNullOrEmpty(outputDirectory))
                    Directory.CreateDirectory(outputDirectory);
            }
            catch (Exception ex)
            {
                // A directory that cannot be written does not stop the extraction of the others
                Console.WriteLine($"Directory could not be written, cannot extract: {outputDirectory}");
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }

            // Check that the directory exists in the model
            if (!Directories.TryGetValue(blockAddress, out var blocks))
            {
                Console.WriteLine($"Directory could not be read, cannot extract: {outputDirectory}");
                return false;
            }

            bool allExtracted = true;

            // The first record of a directory holds its size, and only zeroes follow the records of a block
            if ((long)blocks.Length * Data.Models.ISO9660.Constants.MinimumSectorSize < blocks[0].DirectoryRecords[0].FileSize
                || Array.Exists(blocks, block => Array.Exists(block.UnusedBytes, b => b != 0)))
            {
                Console.WriteLine($"Directory could not be read completely, files can be missing: {outputDirectory}");
                allExtracted = false;
            }

            foreach (var block in blocks)
            {
                foreach (var dr in block.DirectoryRecords)
                {
                    // Don't recurse up or self
                    if (dr.FileName.EqualsExactly(Data.Models.ISO9660.Constants.CurrentDirectory) || dr.FileName.EqualsExactly(Data.Models.ISO9660.Constants.ParentDirectory))
                        continue;

                    string outputPath = Path.Combine(outputDirectory, GetFileName(dr.FileName));
                    if ((dr.Attributes & FileAttributeFlags.DIRECTORY) != 0)
                        allExtracted &= ExtractDirectory(dr.FileBlockAddress, outputPath, includeDebug);
                    else
                        allExtracted &= ExtractFile(dr, outputPath, includeDebug);
                }
            }

            return allExtracted;
        }

        /// <summary>
        /// Extract the file of a directory record
        /// </summary>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="filepath">Path of the output file</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the file extracted, false otherwise</returns>
        private bool ExtractFile(DirectoryRecord dr, string filepath, bool includeDebug)
        {
            // Check that the output file doesn't already exist
            if (File.Exists(filepath) || Directory.Exists(filepath))
            {
                Console.WriteLine($"File/Folder already exists, cannot extract: {filepath}");
                return false;
            }

            // An interleaved file needs a file unit size
            if (dr.FileUnitSize == 0 && dr.InterleaveGapSize != 0)
            {
                Console.WriteLine($"Interleaved file has no file unit size, cannot extract: {filepath}");
                return false;
            }

            try
            {
                lock (_dataSourceLock)
                {
                    if (RawSectorSource is not null && dr.FileSize > 0 && ((dr.Attributes & FileAttributeFlags.CDDA) != 0 || HasForm2Sector(RawSectorSource, dr)))
                        return ExtractRawSectors(RawSectorSource, dr, filepath, includeDebug);

                    // Make sure the file won't EOF
                    // Nothing is read for an empty file, so it can start past the end
                    uint blockCount = GetBlockCount(dr);
                    if (blockCount > 0 && ((GetBlock(dr, blockCount - 1) + 1) * Data.Models.ISO9660.Constants.MinimumSectorSize) > _dataSource.Length)
                    {
                        Console.WriteLine($"File ends past the end of the image, cannot extract: {filepath}");
                        return false;
                    }

                    // Write the output file
                    if (includeDebug) Console.WriteLine($"Extracting: {filepath}");

                    using var fs = File.Open(filepath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                    CopyBlocks(_dataSource, Data.Models.ISO9660.Constants.MinimumSectorSize, dr, dr.FileSize, fs);
                }

                return true;
            }
            catch (Exception ex)
            {
                // A file that cannot be read or written does not stop the extraction of the others
                Console.WriteLine($"File could not be read or written, cannot extract: {filepath}");
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }
        }

        /// <summary>
        /// Extract a CD-DA file as a WAVE file, or a file with Form 2 sectors as a CDXA file, of the raw sectors it is recorded in
        /// </summary>
        /// <param name="rawSectorSource">Raw 2352-byte CD-ROM sectors</param>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="filepath">Path of the output file</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the file extracted, false otherwise</returns>
        /// <remarks>
        /// Both files start with a 44-byte RIFF header. Every sector of the file is written in full (2352 bytes), as a
        /// Form 2 sector holds 2324 bytes, and its subheader tells which video or audio channel it belongs to. Sectors
        /// past the end of the source are reported and left out.
        /// </remarks>
        private static bool ExtractRawSectors(Stream rawSectorSource, DirectoryRecord dr, string filepath, bool includeDebug)
        {
            // Get the number of sectors, and how many of them the source holds
            uint sectorCount = GetBlockCount(dr);
            long sectorsInSource = rawSectorSource.Length / Constants.CDROMSectorSize;
            uint sectorsToWrite = 0;
            while (sectorsToWrite < sectorCount && GetBlock(dr, sectorsToWrite) < sectorsInSource)
            {
                sectorsToWrite++;
            }

            if (sectorsToWrite == 0)
            {
                Console.WriteLine($"File starts past the end of the image, cannot extract: {filepath}");
                return false;
            }

            // A file with Form 2 sectors can end before its size does
            bool cdda = (dr.Attributes & FileAttributeFlags.CDDA) != 0;
            if (!cdda && FindEndOfFile(rawSectorSource, dr, sectorsToWrite, sectorsToWrite < sectorCount, out uint endOfFile))
                sectorsToWrite = sectorCount = endOfFile;

            // Write the output file
            uint dataSize = (uint)(sectorsToWrite * Constants.CDROMSectorSize);
            if (includeDebug) Console.WriteLine($"Extracting as {(cdda ? "WAVE" : "CDXA")}, a 44-byte header added before the raw sectors: {filepath}");

            using var fs = File.Open(filepath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            if (cdda)
                ISO9660.WriteWaveHeader(fs, dataSize);
            else
                WriteCDXAHeader(fs, dr, dataSize);

            CopyBlocks(rawSectorSource, (int)Constants.CDROMSectorSize, dr, dataSize, fs);

            if (sectorsToWrite < sectorCount)
            {
                Console.WriteLine($"File ends past the end of the image, extracted {sectorsToWrite} of {sectorCount} sectors: {filepath}");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Write the 44-byte RIFF/CDXA header of a file with Form 2 sectors
        /// </summary>
        /// <param name="fs">Stream to write to</param>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="dataSize">Number of bytes in the raw sectors that follow the header</param>
        private static void WriteCDXAHeader(Stream fs, DirectoryRecord dr, uint dataSize)
        {
            // TODO: Add a model for the RIFF/CDXA header
            fs.WriteLittleEndian(0x46464952u); // "RIFF"
            fs.WriteLittleEndian(dataSize + 36); // Size of the file - 8
            fs.WriteLittleEndian(0x41584443u); // "CDXA"
            fs.WriteLittleEndian(0x20746D66u); // "fmt "
            fs.WriteLittleEndian(16u); // Size of the format chunk
            fs.WriteBigEndian(dr.OwnerGroupID);
            fs.WriteBigEndian(dr.OwnerUserID);
            fs.WriteBigEndian((ushort)dr.Attributes);
            fs.WriteLittleEndian((ushort)0x4158); // "XA"
            fs.Write([dr.FileNumber, 0, 0, 0, 0, 0, 0, 0], 0, 8);
            fs.WriteLittleEndian(0x61746164u); // "data"
            fs.WriteLittleEndian(dataSize); // Size of the file - 44
        }

        /// <summary>
        /// Copy the blocks of a file to a stream
        /// </summary>
        /// <param name="source">Stream to read from</param>
        /// <param name="blockSize">Number of bytes in a block of the stream to read from</param>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="length">Number of bytes to copy</param>
        /// <param name="fs">Stream to write to</param>
        private static void CopyBlocks(Stream source, int blockSize, DirectoryRecord dr, long length, Stream fs)
        {
            const uint blocksPerChunk = 1024;

            uint block = 0;
            while (length > 0)
            {
                // Read successive blocks at once, an interleaved file has a gap after each file unit
                uint blocksToRead = dr.FileUnitSize != 0 ? dr.FileUnitSize : blocksPerChunk;

                int bytesToRead = (int)Math.Min(length, blocksToRead * blockSize);

                source.SeekIfPossible(GetBlock(dr, block) * blockSize, SeekOrigin.Begin);
                byte[] buffer = source.ReadBytes(bytesToRead);
                fs.Write(buffer, 0, bytesToRead);
                fs.Flush();

                block += blocksToRead;
                length -= bytesToRead;
            }
        }

        /// <summary>
        /// Check if a file has a Form 2 sector
        /// </summary>
        /// <param name="rawSectorSource">Raw 2352-byte CD-ROM sectors</param>
        /// <param name="dr">Directory record of the file</param>
        /// <returns>True if at least one sector of the file is a Form 2 sector, false otherwise</returns>
        private static bool HasForm2Sector(Stream rawSectorSource, DirectoryRecord dr)
        {
            uint sectorCount = GetBlockCount(dr);
            for (uint i = 0; i < sectorCount; i++)
            {
                // The mode is the last byte of the sector header, after 12 sync bytes and 3 address bytes
                long modeOffset = (GetBlock(dr, i) * Constants.CDROMSectorSize) + 15;
                if (modeOffset >= rawSectorSource.Length)
                    return false;

                rawSectorSource.SeekIfPossible(modeOffset, SeekOrigin.Begin);
                if (rawSectorSource.GetSectorMode() == SectorMode.MODE2_FORM2)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Find the sector of a file that is marked as the last one
        /// </summary>
        /// <param name="rawSectorSource">Raw 2352-byte CD-ROM sectors</param>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="sectorCount">Number of sectors to search</param>
        /// <param name="incomplete">True if the size of the file goes past the end of the source, false otherwise</param>
        /// <param name="endOfFile">Number of sectors up to and including the marked one</param>
        /// <returns>True if the file ends at a marked sector, false if only its size tells where it ends</returns>
        /// <remarks>
        /// The size should count 2048 bytes for every sector, but on some discs it is too large, for example because it counts
        /// the 2324 bytes of a Form 2 sector, and covers sectors of the files that follow. A file can also have marks before
        /// its end, so the last one counts.
        /// </remarks>
        private static bool FindEndOfFile(Stream rawSectorSource, DirectoryRecord dr, uint sectorCount, bool incomplete, out uint endOfFile)
        {
            for (endOfFile = sectorCount; endOfFile > 0; endOfFile--)
            {
                // The mode is followed by the subheader: file number, channel number, submode
                rawSectorSource.SeekIfPossible((GetBlock(dr, endOfFile - 1) * Constants.CDROMSectorSize) + 15, SeekOrigin.Begin);
                byte[] header = rawSectorSource.ReadBytes(4);

                // The mark of a sector that is not a valid Mode 2 sector is unknown
                if (header[0] != 2)
                    return false;

                // Bit 7 marks the last sector of a file
                if ((header[3] & 0x80) != 0)
                    return true;

                // If the source ends with data (bit 3), audio (bit 2) or video (bit 1), the end of the file is missing
                if (incomplete && (header[3] & 0x0E) != 0)
                    return false;
            }

            return false;
        }

        /// <summary>
        /// Get the number of blocks that hold the data of a file
        /// </summary>
        private static uint GetBlockCount(DirectoryRecord dr)
            => (uint)(((long)dr.FileSize + Data.Models.ISO9660.Constants.MinimumSectorSize - 1) / Data.Models.ISO9660.Constants.MinimumSectorSize);

        /// <summary>
        /// Get the address of a block of a file
        /// </summary>
        /// <param name="dr">Directory record of the file</param>
        /// <param name="index">Index of the block in the data of the file</param>
        /// <returns>Address of the block in the volume</returns>
        /// <remarks>Unlike in ISO 9660, the blocks of the extended attribute record are the first blocks of the file and count in its size</remarks>
        private static long GetBlock(DirectoryRecord dr, uint index)
        {
            if (dr.FileUnitSize == 0)
                return (long)dr.FileBlockAddress + index;

            long unit = index / dr.FileUnitSize;
            return dr.FileBlockAddress + (unit * (dr.FileUnitSize + dr.InterleaveGapSize)) + (index % dr.FileUnitSize);
        }

        /// <summary>
        /// Get the name of a file or directory, as a name for the output
        /// </summary>
        private static string GetFileName(byte[] name)
            => ISO9660.GetSafeName(ISO9660.UTF8OrLatin1.GetString(name));
    }
}
