using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Models.MicrosoftCabinet;
using SabreTools.IO.Compression.MSZIP;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;

#pragma warning disable CA1822 // Mark members as static
namespace SabreTools.Wrappers
{
    public partial class MicrosoftCabinet : IExtractable
    {
        #region Extension Properties

        /// <summary>
        /// Reference to the next cabinet header
        /// </summary>
        /// <remarks>Only used in multi-file</remarks>
        public MicrosoftCabinet? Next { get; set; }

        /// <summary>
        /// Reference to the next previous header
        /// </summary>
        /// <remarks>Only used in multi-file</remarks>
        public MicrosoftCabinet? Prev { get; set; }

        #endregion

        #region Instance Variables

        /// <summary>
        /// File opened for this cabinet as part of a cabinet set
        /// </summary>
        /// <remarks>Only used in multi-file</remarks>
        private Stream? _setFile;

        #endregion

        #region Cabinet Set

        /// <summary>
        /// Open a cabinet set for reading, if possible
        /// </summary>
        /// <param name="filename">Filename for one cabinet in the set</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>Wrapper representing the set, null on error</returns>
        private static MicrosoftCabinet? OpenSet(string? filename, bool includeDebug)
        {
            // If the file is invalid
            if (string.IsNullOrEmpty(filename))
                return null;
            else if (!File.Exists(filename!))
                return null;

            // Get the full file path and directory
            filename = Path.GetFullPath(filename);

            // Read in the current file and try to parse
            var current = OpenSetFile(filename);
            if (current?.Header is null)
                return null;

            // Seek to the first part of the cabinet set
            while (current.CabinetPrev is not null)
            {
                // Attempt to open the previous cabinet
                var prev = current.OpenPrevious(filename, includeDebug);
                if (prev?.Header is null)
                    break;

                // Close this part, it is opened again below
                current._setFile?.Dispose();

                // Assign previous as new current
                current = prev;
            }

            // Cache the current start of the cabinet set
            var start = current;

            // Read in the cabinet parts sequentially
            while (current.CabinetNext is not null)
            {
                // If the current and next filenames match
                if (Path.GetFileName(filename) == current.CabinetNext)
                    break;

                // Open the next cabinet and try to parse
                var next = current.OpenNext(filename, includeDebug);
                if (next?.Header is null)
                    break;

                // Add the next and previous links, resetting current
                next.Prev = current;
                current.Next = next;
                current = next;
            }

            // Return the start of the set
            return start;
        }

        /// <summary>
        /// Open the next archive, if possible
        /// </summary>
        /// <param name="filename">Filename for one cabinet in the set</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        private MicrosoftCabinet? OpenNext(string? filename, bool includeDebug = false)
        {
            // Ignore invalid archives
            if (string.IsNullOrEmpty(filename))
                return null;

            // Normalize the filename
            filename = Path.GetFullPath(filename);

            // Get if the cabinet has a next part
            string? next = CabinetNext;
            if (string.IsNullOrEmpty(next))
                return null;

            // Get the full next path
            string? folder = Path.GetDirectoryName(filename);
            if (folder is not null)
                next = Path.Combine(folder, next);

            // Open and return the next cabinet
            try
            {
                return OpenSetFile(next!);
            }
            catch
            {
                if (includeDebug) Console.WriteLine($"Error: Cabinet set part {next} could not be opened!");
                return null;
            }
        }

        /// <summary>
        /// Open the previous archive, if possible
        /// </summary>
        /// <param name="filename">Filename for one cabinet in the set</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        private MicrosoftCabinet? OpenPrevious(string? filename, bool includeDebug)
        {
            // Ignore invalid archives
            if (string.IsNullOrEmpty(filename))
                return null;

            // Normalize the filename
            filename = Path.GetFullPath(filename);

            // Get if the cabinet has a previous part
            string? prev = CabinetPrev;
            if (string.IsNullOrEmpty(prev))
                return null;

            // Get the full next path
            string? folder = Path.GetDirectoryName(filename);
            if (folder is not null)
                prev = Path.Combine(folder, prev);

            // Open and return the previous cabinet
            try
            {
                return OpenSetFile(prev!);
            }
            catch
            {
                if (includeDebug) Console.WriteLine($"Error: Cabinet set part {prev} could not be opened!");
                return null;
            }
        }

        /// <summary>
        /// Open a cabinet file as part of a cabinet set
        /// </summary>
        /// <param name="filename">Full path to the cabinet file</param>
        /// <returns>Wrapper representing the cabinet, null on error</returns>
        private static MicrosoftCabinet? OpenSetFile(string filename)
        {
            var stream = File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var cabinet = Create(stream);
            if (cabinet is null)
            {
                stream.Dispose();
                return null;
            }

            cabinet._setFile = stream;
            return cabinet;
        }

        /// <summary>
        /// Close the files opened for this cabinet and all following parts of the set
        /// </summary>
        private void CloseSetFiles()
        {
            for (var cabinet = this; cabinet is not null; cabinet = cabinet.Next)
            {
                cabinet._setFile?.Dispose();
            }
        }

        #endregion

        #region Extraction

        /// <inheritdoc/>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            // Display warning in debug runs
            if (includeDebug) Console.WriteLine("WARNING: LZX and Quantum compression schemes are not supported so some files may be skipped!");

            MicrosoftCabinet? cabinet;
            if (Filename is not null)
            {
                // Open the full set if possible
                cabinet = OpenSet(Filename, includeDebug);
                if (cabinet is null)
                {
                    if (includeDebug) Console.WriteLine($"Cabinet set could not be opened!");
                    cabinet = this;
                }
                else
                {
                    // If we have anything but the first file, avoid extraction to avoid repeat extracts
                    // TODO: This is going to have to take missing parts into account for MSI support
                    if (Filename != cabinet.Filename)
                    {
                        string firstCabName = Path.GetFileName(cabinet.Filename) ?? string.Empty;
                        if (includeDebug) Console.WriteLine($"Only the first cabinet {firstCabName} will be extracted!");

                        cabinet.CloseSetFiles();
                        return false;
                    }
                }
            }
            else
            {
                if (includeDebug) Console.WriteLine($"Cabinet set could not be opened!");
                cabinet = this;
            }

            try
            {
                // If the archive is invalid
                if (cabinet.Folders.Length == 0)
                    return false;

                return cabinet.ExtractSet(Filename, outputDirectory, includeDebug);
            }
            finally
            {
                cabinet.CloseSetFiles();
            }
        }

        /// <summary>
        /// Get filtered array of spanned files for a folder
        /// </summary>
        /// <param name="filename">Filename for one cabinet in the set, if available</param>
        /// <param name="folderIndex">Index of the folder in the cabinet</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>Filtered array of files</returns>
        private CFFILE[] GetSpannedFilesArray(string? filename, int folderIndex, bool includeDebug)
        {
            // Loop through the files
            var filterFiles = GetSpannedFiles(filename, folderIndex, includeDebug);
            List<CFFILE> fileList = [];

            // Filtering, add debug output eventually
            for (int i = 0; i < filterFiles.Length; i++)
            {
                var file = filterFiles[i];

                if (file.FolderIndex == FolderIndex.CONTINUED_PREV_AND_NEXT ||
                    file.FolderIndex == FolderIndex.CONTINUED_FROM_PREV)
                {
                    // debug output for inconsistencies would go here
                    continue;
                }

                fileList.Add(file);
            }

            return [.. fileList];
        }

        /// <summary>
        /// Extract the contents of a cabinet set
        /// </summary>
        /// <param name="cabFilename">Filename for one cabinet in the set, if available</param>
        /// <param name="outputDirectory">Path to the output directory</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all files extracted, false otherwise</returns>
        private bool ExtractSet(string? cabFilename, string outputDirectory, bool includeDebug)
        {
            var cabinet = this;
            var currentCabFilename = cabFilename;
            try
            {
                // Loop through the folders
                int extractedCount = 0;
                while (true)
                {
                    // Loop through the current folders
                    for (int f = 0; f < cabinet.Folders.Length; f++)
                    {
                        if (f == 0 && (cabinet.Files[0].FolderIndex == FolderIndex.CONTINUED_PREV_AND_NEXT
                                       || cabinet.Files[0].FolderIndex == FolderIndex.CONTINUED_FROM_PREV))
                        {
                            continue;
                        }

                        var folder = cabinet.Folders[f];
                        var files = cabinet.GetSpannedFilesArray(currentCabFilename, f, includeDebug);

                        // Skip folders without files
                        if (files.Length == 0)
                            continue;

                        // Ensure folder contains data
                        if (folder.DataCount == 0)
                            return false;
                        if (folder.CabStartOffset <= 0)
                            return false;

                        // Skip unsupported compression types to avoid opening a blank filestream. This can be altered/removed if these types are ever supported.
                        var compressionType = GetCompressionType(folder);
                        if (compressionType == CompressionType.TYPE_QUANTUM || compressionType == CompressionType.TYPE_LZX)
                            continue;

                        var reader = new Reader(cabinet, folder, files);

                        extractedCount += reader.ExtractData(outputDirectory, compressionType, f, includeDebug);
                    }

                    // Move to the next cabinet, if possible
                    cabinet = cabinet.Next;
                    if (cabinet is null)
                        break;

                    currentCabFilename = cabinet.Filename;

                    if (cabinet.Folders.Length == 0)
                        break;
                }

                // Count the files that have to be extracted
                bool completeSet = string.IsNullOrEmpty(CabinetPrev);
                int fileCount = Files.Length;
                var last = this;
                while (last.Next is not null)
                {
                    int toNext = Array.FindAll(last.Files, f => f.FolderIndex == FolderIndex.CONTINUED_TO_NEXT
                        || f.FolderIndex == FolderIndex.CONTINUED_PREV_AND_NEXT).Length;

                    last = last.Next;
                    int fromPrev = Array.FindAll(last.Files, f => f.FolderIndex == FolderIndex.CONTINUED_FROM_PREV
                        || f.FolderIndex == FolderIndex.CONTINUED_PREV_AND_NEXT).Length;

                    // Continued files are listed in both cabinets
                    completeSet &= toNext == fromPrev;
                    fileCount += last.Files.Length - fromPrev;
                }

                completeSet &= string.IsNullOrEmpty(last.CabinetNext);

                return completeSet && extractedCount == fileCount;
            }
            catch (Exception ex)
            {
                if (includeDebug) Console.Error.WriteLine(ex);
                return false;
            }
        }

        /// <summary>
        /// Helper to extract files from a cabinet set
        /// </summary>
        private class Reader
        {
            #region Private Instance Variables

            /// <summary>
            /// Current cabinet file being read from
            /// </summary>
            private MicrosoftCabinet _cabinet;

            /// <summary>
            /// Current folder being read from
            /// </summary>
            private CFFOLDER _folder;

            /// <summary>
            /// Current array of files to be extracted
            /// </summary>
            private readonly CFFILE[] _files;

            /// <summary>
            /// Current number of bytes left to write of the current file
            /// </summary>
            private long _bytesLeft;

            /// <summary>
            /// Current index in the folder of files to extract
            /// </summary>
            private int _fileCounter;

            /// <summary>
            /// Current offset in the cabinet being read from
            /// </summary>
            private long _offset;

            /// <summary>
            /// Current output filestream being written to
            /// </summary>
            private FileStream? _fileStream;

            /// <summary>
            /// Current offset in the uncompressed data of the folder
            /// </summary>
            private long _folderOffset;

            /// <summary>
            /// Number of files that have been extracted correctly
            /// </summary>
            private int _extractedCount;

            /// <summary>
            /// Indicates if a datablock did not match its checksum, was too short or could not be decompressed
            /// </summary>
            private bool _invalidBlock;

            #endregion

            #region Constructors

            public Reader(MicrosoftCabinet cabinet, CFFOLDER folder, CFFILE[] files)
            {
                _cabinet = cabinet;
                _folder = folder;
                _files = files;
                _bytesLeft = _files[0].FileSize;
                _fileCounter = 0;
                _offset = folder.CabStartOffset;
                _fileStream = null;
                _folderOffset = 0;
                _extractedCount = 0;
                _invalidBlock = false;
            }

            #endregion

            /// <summary>
            /// Get stream representing the output file
            /// </summary>
            /// <param name="filename">Filename for the file that will be extracted to</param>
            /// <param name="outputDirectory">Path to the output directory</param>
            /// <returns>Filestream opened for the file</returns>
            private FileStream GetFileStream(string filename, string outputDirectory)
            {
                // Ensure directory separators are consistent
                filename = filename.TrimStart(['\\', '/']);
                if (Path.DirectorySeparatorChar == '\\')
                    filename = filename.Replace('/', '\\');
                else if (Path.DirectorySeparatorChar == '/')
                    filename = filename.Replace('\\', '/');

                // Ensure the full output directory exists
                filename = Path.Combine(outputDirectory, filename);
                var directoryName = Path.GetDirectoryName(filename);
                if (directoryName is not null && !Directory.Exists(directoryName))
                    Directory.CreateDirectory(directoryName);

                // Open the output file for writing
                return File.Open(filename, FileMode.Create, FileAccess.Write, FileShare.None);
            }

            /// <summary>
            /// Read a datablock from a cabinet
            /// </summary>
            /// <param name="includeDebug">True to include debug data, false otherwise</param>
            /// <returns>Read datablock</returns>
            private CFDATA? ReadBlock(bool includeDebug)
            {
                try
                {
                    lock (_cabinet._dataSourceLock)
                    {
                        _cabinet._dataSource.SeekIfPossible(_offset, SeekOrigin.Begin);
                        var dataBlock = new CFDATA();

                        var dataReservedSize = _cabinet.Header.DataReservedSize;

                        dataBlock.Checksum = _cabinet._dataSource.ReadUInt32LittleEndian();
                        dataBlock.CompressedSize = _cabinet._dataSource.ReadUInt16LittleEndian();
                        dataBlock.UncompressedSize = _cabinet._dataSource.ReadUInt16LittleEndian();

                        if (dataReservedSize > 0)
                            dataBlock.ReservedData = _cabinet._dataSource.ReadBytes(dataReservedSize);

                        if (dataBlock.CompressedSize > 0)
                            dataBlock.CompressedData = _cabinet._dataSource.ReadBytes(dataBlock.CompressedSize);

                        _offset = _cabinet._dataSource.Position;

                        // A checksum of 0 means that it was not supplied
                        if (dataBlock.Checksum != 0 && dataBlock.Checksum != ChecksumBlock(dataBlock))
                        {
                            if (includeDebug) Console.Error.WriteLine($"Data block ending at {_offset} does not match its checksum");

                            _invalidBlock = true;
                        }

                        return dataBlock;
                    }
                }
                catch (Exception ex)
                {
                    if (includeDebug) Console.Error.WriteLine(ex);
                    return null;
                }
            }

            /// <summary>
            /// Extract the data from a folder
            /// </summary>
            /// <param name="outputDirectory">Path to the output directory</param>
            /// <param name="compressionType">Type of compression that the folder uses</param>
            /// <param name="folderIndex">Index of the folder in the cabinet</param>
            /// <param name="includeDebug">True to include debug data, false otherwise</param>
            /// <returns>Number of files that have been extracted correctly</returns>
            public int ExtractData(string outputDirectory, CompressionType compressionType, int folderIndex, bool includeDebug)
            {
                var mszip = Decompressor.Create();

                string filename = _files[_fileCounter].Name;
                try
                {
                    _fileStream = GetFileStream(filename, outputDirectory);

                    // Loop through the data blocks
                    // Has to be a while loop instead of a for loop due to cab spanning continue blocks
                    for (int j = 0; j < _folder.DataCount; j++)
                    {
                        var dataBlock = ReadBlock(includeDebug);
                        if (dataBlock is null)
                        {
                            if (includeDebug) Console.Error.WriteLine($"Error extracting file {filename}");
                            return _extractedCount;
                        }

                        // Get the data to be processed
                        byte[] blockData = dataBlock.CompressedData;

                        // If the block is continued, append
                        bool continuedBlock = false;
                        if (dataBlock.UncompressedSize == 0)
                        {
                            if (_cabinet.Next is null)
                                break; // Next cab is missing, continue

                            _cabinet = _cabinet.Next;

                            // CompressionType not updated because there's no way it's possible that it can swap on continued blocks
                            _folder = _cabinet.Folders[0];
                            _offset = _folder.CabStartOffset;
                            var nextBlock = ReadBlock(includeDebug);
                            if (nextBlock is null)
                            {
                                if (includeDebug) Console.Error.WriteLine($"Error extracting file {filename}");
                                return _extractedCount;
                            }

                            byte[] nextData = nextBlock.CompressedData;
                            if (nextData.Length == 0)
                                continue;

                            continuedBlock = true;
                            blockData = [.. blockData, .. nextData];
                            dataBlock.CompressedSize += nextBlock.CompressedSize;
                            dataBlock.UncompressedSize = nextBlock.UncompressedSize;
                        }

                        // Get the uncompressed data block
                        bool valid = true;
                        byte[] data = compressionType switch
                        {
                            CompressionType.TYPE_NONE => blockData,
                            CompressionType.TYPE_MSZIP => DecompressMSZIPBlock(folderIndex, mszip, j, dataBlock, blockData, includeDebug, out valid),

                            // TODO: Unsupported
                            CompressionType.TYPE_QUANTUM => [], //uint quantumWindowBits = (uint)(((ushort)folder.CompressionType >> 8) & 0x1f);
                            CompressionType.TYPE_LZX => [],

                            // Should be impossible
                            CompressionType.MASK_TYPE => [],
                            _ => [],
                        };

                        // Damaged blocks can have wrong data
                        // Files after a block that is too short do not start at their offset
                        if (!valid || data.Length < dataBlock.UncompressedSize)
                            _invalidBlock = true;

                        WriteData(data, outputDirectory);

                        if (continuedBlock)
                            j = 0;
                    }
                }
                catch (Exception ex)
                {
                    if (includeDebug) Console.Error.WriteLine(ex);
                }
                finally
                {
                    CloseFileStream(includeDebug);
                }

                return _extractedCount;
            }

            /// <summary>
            /// Close the current output file, even if it could not be written
            /// </summary>
            /// <param name="includeDebug">True to include debug data, false otherwise</param>
            private void CloseFileStream(bool includeDebug)
            {
                try
                {
                    _fileStream?.Dispose();
                }
                catch (Exception ex)
                {
                    // Disposing tries to write the remaining data again
                    if (includeDebug) Console.Error.WriteLine(ex);
                }
            }

            /// <summary>
            /// Write extracted DataBlocks to a file
            /// </summary>
            /// <param name="data">Data to be written to the output file</param>
            /// <param name="outputDirectory">Path to the output directory</param>
            private void WriteData(byte[] data, string outputDirectory)
            {
                // If there are bytes left to write, and more bytes left to write than the length of the current data to be written.
                if (_bytesLeft > 0 && _bytesLeft >= data.Length)
                {
                    if (_fileStream is null)
                        return;

                    _fileStream.Write(data);
                    _bytesLeft -= data.Length;
                }
                else
                {
                    long tempBytesLeft = _bytesLeft;
                    if (_fileStream is null)
                        return;

                    // If there are still bytes left to write, but less bytes than the length of the current data to be written
                    if (_bytesLeft > 0 && _bytesLeft < data.Length)
                        _fileStream.Write(data, 0, (int)_bytesLeft);

                    // Close and iterate file.
                    if (EndFile(outputDirectory))
                        return;

                    // While the file still has bytes that need to be written to it, but less bytes than the input data still has to be written.
                    while (_bytesLeft < data.Length - tempBytesLeft)
                    {
                        _fileStream.Write(data, (int)tempBytesLeft, (int)_bytesLeft);
                        tempBytesLeft += _bytesLeft;
                        if (EndFile(outputDirectory))
                            return;
                    }

                    _fileStream.Write(data, (int)tempBytesLeft, data.Length - (int)tempBytesLeft);
                    _bytesLeft -= data.Length - tempBytesLeft;
                }

                // Top if block occurs on http://redump.org/disc/107833/ , middle on https://dbox.tools/titles/pc/57520FA0 , bottom still unobserved
                // While loop since this also handles 0 byte files. Example file seen in http://redump.org/disc/93312/ , cab Group17.cab, file TRACKSLOC6DYNTEX_BIN
                while (_bytesLeft == 0)
                {
                    if (EndFile(outputDirectory))
                        break;
                }
            }

            /// <summary>
            /// Finish handling a file and progress to the next file as necessary.
            /// </summary>
            /// <param name="outputDirectory">Path to the output directory</param>
            /// <returns>True the end of the folder has been reached, false otherwise</returns>
            private bool EndFile(string outputDirectory)
            {
                if (_fileStream is null)
                    return false;

                _fileStream.Flush();
                long writtenSize = _fileStream.Position;
                _fileStream.Close();

                // The data is only correct if it was read from the offset of the file
                var file = _files[_fileCounter];
                if (!_invalidBlock && writtenSize == file.FileSize && (file.FileSize == 0 || file.FolderStartOffset == _folderOffset))
                    _extractedCount++;

                _folderOffset += file.FileSize;

                // reached end of folder
                if (_fileCounter + 1 == _files.Length)
                    return true;

                ++_fileCounter;
                _bytesLeft = (int)_files[_fileCounter].FileSize;
                _fileStream = GetFileStream(_files[_fileCounter].Name, outputDirectory);

                return false;
            }
        }

        #endregion

        #region Checksumming

        /// <summary>
        /// The computation and verification of checksums found in CFDATA structure entries cabinet files is
        /// done by using a function described by the following mathematical notation. When checksums are
        /// not supplied by the cabinet file creating application, the checksum field is set to 0 (zero). Cabinet
        /// extracting applications do not compute or verify the checksum if the field is set to 0 (zero).
        /// </summary>
        /// <param name="block">Data block to calculate the checksum of</param>
        /// <returns>Checksum of the sizes, the reserved data and the compressed data</returns>
        private static uint ChecksumBlock(CFDATA block)
        {
            byte[] sizes =
            [
                (byte)block.CompressedSize,
                (byte)(block.CompressedSize >> 8),
                (byte)block.UncompressedSize,
                (byte)(block.UncompressedSize >> 8),
            ];

            return ChecksumData([.. sizes, .. block.ReservedData], ChecksumData(block.CompressedData, 0));
        }

        /// <summary>
        /// Calculate the checksum of a byte array
        /// </summary>
        /// <param name="data">Data to calculate the checksum of</param>
        /// <param name="seed">Checksum to combine with the checksum of the data</param>
        /// <returns>Combined checksum</returns>
        private static uint ChecksumData(byte[] data, uint seed)
        {
            uint checksum = seed;

            // Full little-endian 32-bit values
            int offset = 0;
            for (; offset + 4 <= data.Length; offset += 4)
            {
                checksum ^= (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
            }

            // The remaining bytes are in big-endian order
            uint remainder = 0;
            for (; offset < data.Length; offset++)
            {
                remainder = (remainder << 8) | data[offset];
            }

            return checksum ^ remainder;
        }

        #endregion
    }
}
