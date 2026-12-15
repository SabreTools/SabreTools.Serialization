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
        /// <inheritdoc/>
        /// <remarks>The data fork of every file is extracted</remarks>
        public bool Extract(string outputDirectory, bool includeDebug)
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

            // A catalog file whose leaf nodes are not all read lacks the entries of their records
            uint leafRecordCount = Model.CatalogHeaderNode?.HeaderRecord.LeafRecordCount ?? 0;
            if (catalogRecords.Length < leafRecordCount)
            {
                if (includeDebug) Console.WriteLine($"Catalog records not read, entries can be missing: {leafRecordCount - catalogRecords.Length} of {leafRecordCount}");

                succeeded = false;
            }

            return succeeded;
        }

        #region Helpers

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
                return ExtractFork(file.DataLogicalLength, extents, filePath, includeDebug);
            }
            catch (Exception ex)
            {
                // An entry that cannot be written does not stop the extraction of the others
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }
        }

        /// <summary>
        /// Extract a fork to a file
        /// </summary>
        /// <param name="size">Size of the fork in bytes</param>
        /// <param name="extents">Extents of the fork</param>
        /// <param name="filePath">Path of the file to write</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the whole fork was written, false otherwise</returns>
        private bool ExtractFork(long size, ExtentDescriptor[] extents, string filePath, bool includeDebug)
        {
            if (File.Exists(filePath))
            {
                if (includeDebug) Console.WriteLine($"File already exists, cannot extract: {filePath}");
                return false;
            }

            // Make sure the fork is in its extents and won't EOF before the file is created
            for (long position = 0; position < size;)
            {
                long dataOffset = Model.GetDataOffset(extents, position, out long available);
                long count = Math.Min(available, size - position);
                if (dataOffset < 0 || dataOffset + count > _dataSource.Length)
                {
                    if (includeDebug) Console.WriteLine($"Data fork beyond its extents or the data, cannot extract: {filePath}");
                    return false;
                }

                position += count;
            }

            if (includeDebug) Console.WriteLine($"Extracting: {filePath}");

            const int chunkSize = 2048 * 1024;

            using var fs = File.Open(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            long written = 0;
            while (written < size)
            {
                long dataOffset = Model.GetDataOffset(extents, written, out long available);
                int count = (int)Math.Min(Math.Min(available, size - written), chunkSize);

                byte[] buffer;
                lock (_dataSourceLock)
                {
                    _dataSource.SeekIfPossible(dataOffset, SeekOrigin.Begin);
                    buffer = _dataSource.ReadBytes(count);
                }

                fs.Write(buffer, 0, count);
                written += count;
            }

            return true;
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

        #endregion
    }
}
