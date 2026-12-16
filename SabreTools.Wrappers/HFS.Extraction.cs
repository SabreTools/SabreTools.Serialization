using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFS;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Wrappers
{
    public partial class HFS : IExtractable
    {
        /// <summary>
        /// Get the offset in the data of an offset in a fork
        /// </summary>
        /// <param name="forkOffset">Offset in the fork</param>
        /// <param name="available">Number of bytes from the offset to the end of its extent</param>
        /// <returns>Offset from the start of the data, -1 if the offset is beyond the extents of the fork</returns>
        internal delegate long DataOffsetGetter(long forkOffset, out long available);

        /// <inheritdoc/>
        /// <remarks>
        /// The data fork of every file is extracted, then the Finder information and the resource fork of every file and
        /// directory but the root directory with <see cref="ExtractAppleDouble"/>. An HFS volume with an embedded HFS
        /// Plus volume, an HFS wrapper, is extracted with <see cref="ExtractWrapper"/> to directories named after the
        /// volume.
        /// </remarks>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            var embeddedVolume = GetEmbeddedVolume();
            if (embeddedVolume is not null)
                return ExtractWrapper(embeddedVolume, outputDirectory, ISO9660.GetSafeName(VolumeName), includeDebug);

            return ExtractFiles(outputDirectory, includeDebug);
        }

        #region Helpers

        /// <summary>
        /// Extract the Finder information and the resource fork of a file or a directory to an AppleDouble file next to
        /// it, named "._" followed by its name
        /// </summary>
        /// <param name="dataSource">Data that holds the resource fork</param>
        /// <param name="dataSourceLock">Lock of the data</param>
        /// <param name="finderInfo">Finder information followed by the extended Finder information</param>
        /// <param name="resourceForkSize">Size of the resource fork in bytes</param>
        /// <param name="getResourceForkOffset">Gets the offset in the data of an offset in the resource fork</param>
        /// <param name="parentPath">Output path of the directory that holds the file or the directory</param>
        /// <param name="name">Name of the file or the directory</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the AppleDouble file was written with the resource fork or is not needed, false otherwise</returns>
        /// <remarks>
        /// The AppleDouble file is written in the layout macOS writes when it copies a file or a folder to a volume that
        /// has no Finder information and no resource forks, such as FAT. Like macOS, no AppleDouble file is written for
        /// an entry whose Finder information is all zeros and whose resource fork is empty. A resource fork that cannot
        /// be extracted is left out of the AppleDouble file, and the result is false.
        /// </remarks>
        internal static bool ExtractAppleDouble(Stream dataSource, object dataSourceLock, byte[] finderInfo, long resourceForkSize, DataOffsetGetter getResourceForkOffset, string parentPath, string name, bool includeDebug)
        {
            try
            {
                string appleDoublePath = Path.Combine(parentPath, $"._{ISO9660.GetSafeName(name)}");

                // The AppleDouble file holds the length of the resource fork in 32 bits, a larger resource fork or one
                // beyond its extents or the data is left out
                bool extractFork = resourceForkSize <= uint.MaxValue && IsForkInData(dataSource, resourceForkSize, getResourceForkOffset);
                if (!extractFork)
                {
                    if (includeDebug) Console.WriteLine($"Resource fork too large or beyond its extents or the data, cannot extract: {appleDoublePath}");

                    resourceForkSize = 0;
                }

                if (resourceForkSize == 0 && Array.TrueForAll(finderInfo, b => b == 0))
                    return extractFork;

                byte[] header = ISO9660.GetAppleDoubleHeader(finderInfo, (uint)resourceForkSize);
                return ExtractFork(dataSource, dataSourceLock, header, resourceForkSize, getResourceForkOffset, appleDoublePath, includeDebug) && extractFork;
            }
            catch (Exception ex)
            {
                // An AppleDouble file that cannot be written, such as one with the name of a directory, does not stop the others
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }
        }

        /// <summary>
        /// Extract the Finder information and the resource forks of the files and the directories to AppleDouble files
        /// </summary>
        /// <param name="catalogRecords">Leaf records of the catalog file</param>
        /// <param name="directories">Parent ID and name of the directories by their ID</param>
        /// <param name="paths">Output paths by directory ID, null for directories that are not reachable</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all AppleDouble files were written with their resource forks or are not needed, false otherwise</returns>
        private bool ExtractAppleDoubleFiles(CatalogRecord[] catalogRecords, Dictionary<uint, KeyValuePair<uint, string>> directories, Dictionary<uint, string?> paths, bool includeDebug)
        {
            bool succeeded = true;
            foreach (var record in catalogRecords)
            {
                byte[] finderInfo;
                long resourceForkSize = 0;
                ExtentDescriptor[] resourceExtents = [];
                if (record is DirectoryRecord directory)
                {
                    finderInfo = GetFinderInfo(directory.FinderInfo, directory.ExtendedFinderInfo);
                }
                else if (record is FileRecord file)
                {
                    finderInfo = GetFinderInfo(file.FinderInfo, file.ExtendedFinderInfo);
                    resourceForkSize = file.ResourceLogicalLength;
                    resourceExtents = Model.GetForkExtents(file.FileID, ForkType.RESOURCE, file.ResourceExtents);
                }
                else
                {
                    continue;
                }

                // Entries that are not reachable are not extracted, and the root directory, the output directory, has no
                // parent on the volume
                string? parentPath = GetDirectoryPath(record.Key.ParentID, directories, paths);
                if (parentPath is not null)
                    succeeded &= ExtractAppleDouble(_dataSource, _dataSourceLock, finderInfo, resourceForkSize, (long forkOffset, out long available) => Model.GetDataOffset(resourceExtents, forkOffset, out available), parentPath, GetName(record.Key.Name, NameEncoding), includeDebug);
            }

            return succeeded;
        }

        /// <summary>
        /// Create a directory and extract the data fork of a file in it
        /// </summary>
        /// <param name="directoryPath">Output path of the directory</param>
        /// <param name="file">File to extract in the directory, null to create the directory only</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the directory and the file were written, false otherwise</returns>
        private bool ExtractEntry(string directoryPath, FileRecord? file, bool includeDebug)
        {
            try
            {
                // The record of a directory can follow the records of its contents
                Directory.CreateDirectory(directoryPath);
                if (file is null)
                    return true;

                string filePath = Path.Combine(directoryPath, ISO9660.GetSafeName(GetName(file.Key.Name, NameEncoding)));
                var extents = Model.GetForkExtents(file.FileID, ForkType.DATA, file.DataExtents);
                return ExtractFork(_dataSource, _dataSourceLock, [], file.DataLogicalLength, (long forkOffset, out long available) => Model.GetDataOffset(extents, forkOffset, out available), filePath, includeDebug);
            }
            catch (Exception ex)
            {
                // An entry that cannot be written does not stop the extraction of the others
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }
        }

        /// <summary>
        /// Extract the files of the volume
        /// </summary>
        /// <param name="outputDirectory">Output directory to write to</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all files were extracted, false otherwise</returns>
        private bool ExtractFiles(string outputDirectory, bool includeDebug)
        {
            // Map the parent ID and the name of the directories by their ID
            var catalogRecords = CatalogRecords;
            var directories = new Dictionary<uint, KeyValuePair<uint, string>>();
            foreach (var record in catalogRecords)
            {
                if (record is DirectoryRecord directory)
                    directories[directory.DirectoryID] = new KeyValuePair<uint, string>(directory.Key.ParentID, GetName(directory.Key.Name, NameEncoding));
            }

            // The contents of the root directory are extracted to the output directory
            var paths = new Dictionary<uint, string?> { [Constants.RootDirectoryID] = outputDirectory };

            bool succeeded = true;
            foreach (var record in catalogRecords)
            {
                if (record is DirectoryRecord directory)
                {
                    string? directoryPath = GetDirectoryPath(directory.DirectoryID, directories, paths);
                    if (directoryPath is null)
                    {
                        if (includeDebug) Console.WriteLine($"Directory not reachable from the root directory, cannot extract: {directory.DirectoryID}");

                        succeeded = false;
                        continue;
                    }

                    if (includeDebug) Console.WriteLine($"Extracting to directory: {directoryPath}");

                    succeeded &= ExtractEntry(directoryPath, null, includeDebug);
                }
                else if (record is FileRecord file)
                {
                    string? parentPath = GetDirectoryPath(file.Key.ParentID, directories, paths);
                    if (parentPath is null)
                    {
                        if (includeDebug) Console.WriteLine($"File not reachable from the root directory, cannot extract: {file.FileID}");

                        succeeded = false;
                        continue;
                    }

                    succeeded &= ExtractEntry(parentPath, file, includeDebug);
                }
            }

            // The AppleDouble files follow all directories and data forks, so that they don't take the place of a file or
            // a directory of the volume with the same name
            succeeded &= ExtractAppleDoubleFiles(catalogRecords, directories, paths, includeDebug);

            // A catalog file whose leaf nodes are not all read lacks the entries of their records
            uint leafRecordCount = Model.CatalogHeaderNode?.HeaderRecord.LeafRecordCount ?? 0;
            if (catalogRecords.Length < leafRecordCount)
            {
                if (includeDebug) Console.WriteLine($"Catalog records not read, entries can be missing: {leafRecordCount - catalogRecords.Length} of {leafRecordCount}");

                succeeded = false;
            }

            return succeeded;
        }

        /// <summary>
        /// Extract a fork to a file
        /// </summary>
        /// <param name="dataSource">Data that holds the fork</param>
        /// <param name="dataSourceLock">Lock of the data</param>
        /// <param name="header">Bytes to write before the fork, such as the header of an AppleDouble file</param>
        /// <param name="size">Size of the fork in bytes</param>
        /// <param name="getDataOffset">Gets the offset in the data of an offset in the fork</param>
        /// <param name="filePath">Path of the file to write</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the whole fork was written, false otherwise</returns>
        internal static bool ExtractFork(Stream dataSource, object dataSourceLock, byte[] header, long size, DataOffsetGetter getDataOffset, string filePath, bool includeDebug)
        {
            if (File.Exists(filePath))
            {
                if (includeDebug) Console.WriteLine($"File already exists, cannot extract: {filePath}");
                return false;
            }

            // Make sure the fork is in its extents and won't EOF before the file is created
            if (!IsForkInData(dataSource, size, getDataOffset))
            {
                if (includeDebug) Console.WriteLine($"Data fork beyond its extents or the data, cannot extract: {filePath}");
                return false;
            }

            if (includeDebug) Console.WriteLine($"Extracting: {filePath}");

            const int chunkSize = 2048 * 1024;

            using var fs = File.Open(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            fs.Write(header, 0, header.Length);

            long written = 0;
            while (written < size)
            {
                long dataOffset = getDataOffset(written, out long available);
                int count = (int)Math.Min(Math.Min(available, size - written), chunkSize);

                byte[] buffer;
                lock (dataSourceLock)
                {
                    dataSource.SeekIfPossible(dataOffset, SeekOrigin.Begin);
                    buffer = dataSource.ReadBytes(count);
                }

                fs.Write(buffer, 0, count);
                written += count;
            }

            return true;
        }

        /// <summary>
        /// Extract an HFS wrapper, the volume and the HFS Plus volume embedded in it
        /// </summary>
        /// <param name="embeddedVolume">HFS Plus volume embedded in the volume</param>
        /// <param name="outputDirectory">Output directory to write to</param>
        /// <param name="directoryName">Name of the directory for the files of the HFS Plus volume</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all files were extracted, false otherwise</returns>
        /// <remarks>
        /// The files of the volume, which systems without HFS Plus show instead of the HFS Plus volume, are extracted to
        /// a directory of the same name followed by " (HFS wrapper)"
        /// </remarks>
        internal bool ExtractWrapper(HFSPlus embeddedVolume, string outputDirectory, string directoryName, bool includeDebug)
        {
            bool succeeded = embeddedVolume.Extract(Path.Combine(outputDirectory, directoryName), includeDebug);
            succeeded &= ExtractFiles(Path.Combine(outputDirectory, $"{directoryName} (HFS wrapper)"), includeDebug);
            return succeeded;
        }

        /// <summary>
        /// Get the default encoding of the names, Mac OS Roman
        /// </summary>
        internal static Encoding GetDefaultEncoding()
        {
#if NET462_OR_GREATER || NETCOREAPP
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif

            return Encoding.GetEncoding(10000);
        }

        /// <summary>
        /// Get the output path of a directory
        /// </summary>
        /// <param name="directoryId">ID of the directory</param>
        /// <param name="directories">Parent ID and name of the directories by their ID</param>
        /// <param name="paths">Output paths by directory ID, null for directories that are not reachable</param>
        /// <returns>Output path of the directory, null if it is not reachable from the root directory</returns>
        internal static string? GetDirectoryPath(uint directoryId, Dictionary<uint, KeyValuePair<uint, string>> directories, Dictionary<uint, string?> paths)
        {
            // Follow the parents up to a directory with a known path, at most as many as there are directories
            List<uint> chain = [];
            uint id = directoryId;
            while (!paths.ContainsKey(id))
            {
                // Directories in a loop or without a parent are not reachable
                if (chain.Count >= directories.Count || !directories.TryGetValue(id, out var directory))
                {
                    paths[id] = null;
                    break;
                }

                chain.Add(id);
                id = directory.Key;
            }

            // Build the paths from the known one down, the directories in an unreachable one are not reachable
            string? path = paths[id];
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                if (path is not null)
                    path = Path.Combine(path, ISO9660.GetSafeName(directories[chain[i]].Value));

                paths[chain[i]] = path;
            }

            return path;
        }

        /// <summary>
        /// Get the Finder information of a directory as it is recorded, followed by its extended Finder information
        /// </summary>
        /// <param name="info">Finder information of the directory</param>
        /// <param name="extendedInfo">Extended Finder information of the directory</param>
        /// <returns>32 bytes of Finder information</returns>
        internal static byte[] GetFinderInfo(DirectoryFinderInfo info, ExtendedDirectoryFinderInfo extendedInfo)
        {
            byte[] finderInfo = new byte[32];
            int offset = 0;

            finderInfo.WriteBigEndian(ref offset, info.Rect.Top);
            finderInfo.WriteBigEndian(ref offset, info.Rect.Left);
            finderInfo.WriteBigEndian(ref offset, info.Rect.Bottom);
            finderInfo.WriteBigEndian(ref offset, info.Rect.Right);
            finderInfo.WriteBigEndian(ref offset, (ushort)info.Flags);
            finderInfo.WriteBigEndian(ref offset, info.Location.V);
            finderInfo.WriteBigEndian(ref offset, info.Location.H);
            finderInfo.WriteBigEndian(ref offset, info.View);

            finderInfo.WriteBigEndian(ref offset, extendedInfo.ScrollPosition.V);
            finderInfo.WriteBigEndian(ref offset, extendedInfo.ScrollPosition.H);
            finderInfo.WriteBigEndian(ref offset, extendedInfo.OpenChain);
            finderInfo[offset++] = extendedInfo.Script;
            finderInfo[offset++] = extendedInfo.ExtendedFlags;
            finderInfo.WriteBigEndian(ref offset, extendedInfo.CommentID);
            finderInfo.WriteBigEndian(ref offset, extendedInfo.PutAway);

            return finderInfo;
        }

        /// <summary>
        /// Get the Finder information of a file as it is recorded, followed by its extended Finder information
        /// </summary>
        /// <param name="info">Finder information of the file</param>
        /// <param name="extendedInfo">Extended Finder information of the file</param>
        /// <returns>32 bytes of Finder information</returns>
        internal static byte[] GetFinderInfo(FileFinderInfo info, ExtendedFileFinderInfo extendedInfo)
        {
            byte[] finderInfo = new byte[32];
            int offset = 0;

            finderInfo.Write(ref offset, info.FileType);
            finderInfo.Write(ref offset, info.Creator);
            finderInfo.WriteBigEndian(ref offset, (ushort)info.Flags);
            finderInfo.WriteBigEndian(ref offset, info.Location.V);
            finderInfo.WriteBigEndian(ref offset, info.Location.H);
            finderInfo.WriteBigEndian(ref offset, info.Folder);

            finderInfo.WriteBigEndian(ref offset, extendedInfo.IconID);
            finderInfo.Write(ref offset, extendedInfo.Reserved);
            finderInfo[offset++] = extendedInfo.Script;
            finderInfo[offset++] = extendedInfo.ExtendedFlags;
            finderInfo.WriteBigEndian(ref offset, extendedInfo.CommentID);
            finderInfo.WriteBigEndian(ref offset, extendedInfo.PutAway);

            return finderInfo;
        }

        /// <summary>
        /// Get a name from its characters
        /// </summary>
        /// <param name="name">Characters of the name</param>
        /// <param name="encoding">Encoding of the characters</param>
        internal static string GetName(byte[] name, Encoding encoding) => GetName(name, 0, name.Length, encoding);

        /// <summary>
        /// Get a name from its characters
        /// </summary>
        /// <param name="bytes">Array that holds the characters</param>
        /// <param name="index">Index of the first character</param>
        /// <param name="count">Number of characters</param>
        /// <param name="encoding">Encoding of the characters</param>
        /// <remarks>Mac OS Roman 0xBD is GREEK CAPITAL LETTER OMEGA as in the mapping of Apple, code page 10000 has OHM SIGN</remarks>
        internal static string GetName(byte[] bytes, int index, int count, Encoding encoding)
        {
            string name = encoding.GetString(bytes, index, count);
            if (encoding.CodePage == 10000)
                name = name.Replace('\u2126', '\u03A9');

            return name;
        }

        /// <summary>
        /// Get the string in a field that holds a length byte and the characters
        /// </summary>
        /// <param name="field">Field of the string, such as the volume name</param>
        /// <param name="encoding">Encoding of the characters</param>
        /// <returns>String of the characters that the length byte claims, up to the end of the field</returns>
        internal static string GetPascalString(byte[] field, Encoding encoding)
        {
            int length = field[0];
            if (length > field.Length - 1)
                length = field.Length - 1;

            return GetName(field, 1, length, encoding);
        }

        /// <summary>
        /// Check if a fork is in its extents and in the data
        /// </summary>
        /// <param name="dataSource">Data that holds the fork</param>
        /// <param name="size">Size of the fork in bytes</param>
        /// <param name="getDataOffset">Gets the offset in the data of an offset in the fork</param>
        /// <returns>True if the whole fork is in its extents and in the data, false otherwise</returns>
        private static bool IsForkInData(Stream dataSource, long size, DataOffsetGetter getDataOffset)
        {
            for (long position = 0; position < size;)
            {
                long dataOffset = getDataOffset(position, out long available);
                long count = Math.Min(available, size - position);
                if (dataOffset < 0 || dataOffset + count > dataSource.Length)
                    return false;

                position += count;
            }

            return true;
        }

        #endregion
    }
}
