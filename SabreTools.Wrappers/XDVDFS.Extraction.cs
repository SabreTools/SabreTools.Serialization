using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SabreTools.Data.Models.XDVDFS;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Wrappers
{
    public partial class XDVDFS : IExtractable
    {
        #region Extraction State

        /// <summary>
        /// List of extracted directories by their sector offset
        /// </summary>
        private readonly HashSet<uint> extractedDirectories = [];

        /// <summary>
        /// List of the directories that are being extracted, from the root directory to the current one, by their sector offset
        /// </summary>
        private readonly HashSet<uint> openDirectories = [];

        /// <summary>
        /// Indicates if a directory was found that is recorded in itself or in one of its subdirectories
        /// </summary>
        private bool loopFound;

        /// <summary>
        /// List of extracted files by their sector offset
        /// </summary>
        private readonly Dictionary<uint, uint> extractedFiles = [];

        #endregion

        /// <inheritdoc/>
        public virtual bool Extract(string outputDirectory, bool includeDebug)
        {
            // Clear the extraction state
            extractedFiles.Clear();

            // Cache the current offset
            long initialOffset = _dataSource.Position;

            // Extract files from all directories from root directory
            return ExtractDescriptor(outputDirectory, includeDebug, initialOffset, VolumeDescriptor.RootOffset);
        }

        /// <summary>
        /// Extracts all directory records recursively from directory descriptor
        /// </summary>
        public bool ExtractDescriptor(string outputDirectory, bool includeDebug, long initialOffset, uint sectorNumber)
        {
            // Clear the directory state
            extractedDirectories.Clear();
            openDirectories.Clear();
            loopFound = false;

            return ExtractDirectory(outputDirectory, includeDebug, initialOffset, sectorNumber);
        }

        /// <summary>
        /// Extracts a directory and all of its subdirectories from its directory descriptor
        /// </summary>
        private bool ExtractDirectory(string outputDirectory, bool includeDebug, long initialOffset, uint sectorNumber)
        {
            // If no descriptor exists at that sector, we cannot extract from it
            if (!DirectoryDescriptors.ContainsKey(sectorNumber))
                return false;

            // After a loop was found, each directory is extracted once
            // Note: The number of paths to directories that record each other grows factorially
            if (loopFound && extractedDirectories.Contains(sectorNumber))
                return true;

            // A directory that is recorded in itself or in one of its subdirectories is not extracted again
            if (!openDirectories.Add(sectorNumber))
            {
                loopFound = true;
                return true;
            }

            bool allExtracted = true;

            // Extract directory records within directory descriptor
            foreach (var dr in DirectoryDescriptors[sectorNumber].DirectoryRecords)
            {
                // Skip invalid records
                if (dr.FilenameLength == 0 || dr.Filename is null)
                {
                    if (includeDebug) Console.WriteLine($"Empty filename in directory record at sector {sectorNumber}");

                    // A record without data, like zeroes after the last record, is not a failure
                    if (dr.ExtentSize > 0)
                        allExtracted = false;

                    continue;
                }

                string outputPath = Path.Combine(outputDirectory, Encoding.UTF8.GetString(dr.Filename));

                // If record is a directory, create it and extract child records
                if ((dr.FileFlags & FileFlags.DIRECTORY) == FileFlags.DIRECTORY)
                {
                    if (!string.IsNullOrEmpty(outputPath) && !Directory.Exists(outputPath))
                        Directory.CreateDirectory(outputPath);

                    // An empty directory has no directory descriptor
                    if (dr.ExtentSize > 0 || DirectoryDescriptors.ContainsKey(dr.ExtentOffset))
                        allExtracted &= ExtractDirectory(outputPath, includeDebug, initialOffset, dr.ExtentOffset);
                }
                else
                {
                    // Skip invalid file location
                    // An empty file reads no data, so its sector can be after the end of the image
                    if (dr.ExtentSize > 0 && (((long)dr.ExtentOffset) * Constants.SectorSize) + dr.ExtentSize > _dataSource.Length)
                    {
                        if (includeDebug) Console.WriteLine($"Invalid file location for file {outputPath} at sector {dr.ExtentOffset}");

                        allExtracted = false;
                        continue;
                    }

                    // Check that the file hasn't been extracted already
                    // An empty file reads no data, so it can share its sector with any other file
                    if (dr.ExtentSize > 0 && extractedFiles.ContainsKey(dr.ExtentOffset))
                    {
                        if (includeDebug) Console.WriteLine($"File {outputPath} at sector {dr.ExtentOffset} already extracted");
                        continue;
                    }

                    // Read and extract the file extent
                    const uint chunkSize = 2048 * 1024;
                    lock (_dataSourceLock)
                    {
                        long fileOffset = ((long)dr.ExtentOffset) * Constants.SectorSize;
                        _dataSource.SeekIfPossible(initialOffset + fileOffset, SeekOrigin.Begin);

                        // Get the length, and make sure it won't EOF
                        uint length = dr.ExtentSize;
                        if (length > _dataSource.Length - _dataSource.Position)
                        {
                            allExtracted = false;
                            break;
                        }

                        // Write the output file
                        if (includeDebug) Console.WriteLine($"Extracting: {outputPath}");
                        using var fs = File.Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                        while (length > 0)
                        {
                            int bytesToRead = (int)Math.Min(length, chunkSize);

                            byte[] buffer = _dataSource.ReadBytes(bytesToRead);
                            fs.Write(buffer, 0, bytesToRead);
                            fs.Flush();

                            length -= (uint)bytesToRead;
                        }
                    }

                    // Mark the file as extracted
                    if (dr.ExtentSize > 0)
                        extractedFiles.Add(dr.ExtentOffset, dr.ExtentSize);

                    // Don't set any file attributes if file is normal
                    if ((dr.FileFlags & FileFlags.NORMAL) == FileFlags.NORMAL)
                        continue;

                    // Copy over hidden flag
                    if ((dr.FileFlags & FileFlags.HIDDEN) == FileFlags.HIDDEN)
                        File.SetAttributes(outputPath, FileAttributes.Hidden);

                    // Copy over read-only flag
                    if ((dr.FileFlags & FileFlags.READ_ONLY) == FileFlags.READ_ONLY)
                        File.SetAttributes(outputPath, FileAttributes.ReadOnly);

                    // Copy over system flag
                    if ((dr.FileFlags & FileFlags.SYSTEM) == FileFlags.SYSTEM)
                        File.SetAttributes(outputPath, FileAttributes.System);

                    // Copy over archive flag
                    if ((dr.FileFlags & FileFlags.ARCHIVE) == FileFlags.ARCHIVE)
                        File.SetAttributes(outputPath, FileAttributes.Archive);
                }
            }

            // Mark the directory as extracted
            openDirectories.Remove(sectorNumber);
            extractedDirectories.Add(sectorNumber);

            return allExtracted;
        }
    }
}
