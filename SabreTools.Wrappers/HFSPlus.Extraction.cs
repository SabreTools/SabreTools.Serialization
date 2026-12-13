using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.Numerics.Extensions;
using ForkType = SabreTools.Data.Models.HFS.ForkType;

namespace SabreTools.Wrappers
{
    public partial class HFSPlus : IExtractable
    {
        /// <inheritdoc/>
        /// <remarks>
        /// The data fork of every file is extracted. A hard link file is extracted with the data fork of the indirect
        /// node file that it refers to, which is in the metadata folder in the root folder. If the indirect node file
        /// is not found, the data fork of the hard link file is extracted, and the result is false. A symbolic link
        /// file, with the file type "slnk" and the creator "rhap", is extracted as it is stored: a file with the path
        /// of its target as its data fork. The contents of a compressed file, with the owner flag UF_COMPRESSED, are
        /// not extracted: they are in its attributes or its resource fork, which are not read. Its data fork is
        /// extracted, and the result is false.
        /// </remarks>
        public bool Extract(string outputDirectory, bool includeDebug)
        {
            // Map the parent ID and the name of the folders by their ID
            var catalogRecords = CatalogRecords;
            var folders = new Dictionary<uint, KeyValuePair<uint, string>>();
            foreach (var record in catalogRecords)
            {
                if (record is FolderRecord folder)
                    folders[folder.FolderID] = new KeyValuePair<uint, string>(folder.Key.ParentID, GetName(folder.Key.Name));
            }

            var indirectNodes = GetIndirectNodes(catalogRecords);

            // The contents of the root folder are extracted to the output directory
            var paths = new Dictionary<uint, string?> { [Constants.RootFolderID] = outputDirectory };

            bool succeeded = true;
            foreach (var record in catalogRecords)
            {
                if (record is FolderRecord folder)
                {
                    string? folderPath = HFS.GetDirectoryPath(folder.FolderID, folders, paths);
                    if (folderPath is null)
                    {
                        if (includeDebug) Console.WriteLine($"Folder not reachable from the root folder, cannot extract: {folder.FolderID}");

                        succeeded = false;
                        continue;
                    }

                    if (includeDebug) Console.WriteLine($"Extracting to directory: {folderPath}");

                    succeeded &= ExtractEntry(folderPath, null, indirectNodes, includeDebug);
                }
                else if (record is FileRecord file)
                {
                    string? parentPath = HFS.GetDirectoryPath(file.Key.ParentID, folders, paths);
                    if (parentPath is null)
                    {
                        if (includeDebug) Console.WriteLine($"File not reachable from the root folder, cannot extract: {file.FileID}");

                        succeeded = false;
                        continue;
                    }

                    succeeded &= ExtractEntry(parentPath, file, indirectNodes, includeDebug);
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
        /// Create a folder and extract the data fork of a file in it
        /// </summary>
        /// <param name="folderPath">Output path of the folder</param>
        /// <param name="file">File to extract in the folder, null to create the folder only</param>
        /// <param name="indirectNodes">Indirect node files in the metadata folder by their name</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if the folder and the file were written, false otherwise</returns>
        private bool ExtractEntry(string folderPath, FileRecord? file, Dictionary<string, FileRecord> indirectNodes, bool includeDebug)
        {
            try
            {
                // The record of a folder can follow the records of its contents
                Directory.CreateDirectory(folderPath);
                if (file is null)
                    return true;

                // A hard link file has the contents of its indirect node file, whose name is "iNode" and its link reference
                var contents = file;
                bool isHardLink = IsHardLink(file);
                if (isHardLink && indirectNodes.TryGetValue(Constants.IndirectNodePrefix + file.Permissions.Special.ToString(CultureInfo.InvariantCulture), out var node))
                    contents = node;

                // A size above the largest file size is beyond the extents too
                long size = (long)Math.Min(contents.DataFork.LogicalSize, long.MaxValue);

                string filePath = Path.Combine(folderPath, ISO9660.GetSafeName(GetName(file.Key.Name)));
                var extents = Model.GetForkExtents(contents.FileID, ForkType.DATA, contents.DataFork.Extents);
                bool written = HFS.ExtractFork(_dataSource, _dataSourceLock, size, (long forkOffset, out long available) => Model.GetDataOffset(extents, forkOffset, out available), filePath, includeDebug);

                // A hard link file whose indirect node file is not found is extracted with its own data fork
                if (isHardLink && contents == file)
                {
                    if (includeDebug) Console.WriteLine($"Indirect node file not found, contents not extracted: {filePath}");

                    return false;
                }

                // The contents of a compressed file are in its attributes or its resource fork, which are not read
                if ((contents.Permissions.OwnerFlags & Constants.CompressedOwnerFlag) == 0)
                    return written;

                if (includeDebug) Console.WriteLine($"Compressed file, contents not extracted: {filePath}");

                return false;
            }
            catch (Exception ex)
            {
                // An entry that cannot be written does not stop the extraction of the others
                if (includeDebug) Console.Error.WriteLine(ex);

                return false;
            }
        }

        /// <summary>
        /// Get the files in the metadata folder by their name
        /// </summary>
        /// <param name="catalogRecords">Leaf records of the catalog file</param>
        /// <returns>Files in the metadata folder by their name, the indirect node files among them</returns>
        private static Dictionary<string, FileRecord> GetIndirectNodes(CatalogRecord[] catalogRecords)
        {
            var nodes = new Dictionary<string, FileRecord>();

            // The metadata folder is in the root folder
            uint metadataFolderId = 0;
            foreach (var record in catalogRecords)
            {
                if (record is FolderRecord folder
                    && folder.Key.ParentID == Constants.RootFolderID
                    && GetName(folder.Key.Name) == Constants.MetadataFolderName)
                {
                    metadataFolderId = folder.FolderID;
                }
            }

            // The name of an indirect node file is "iNode" and its link reference, the name is not read as a number
            foreach (var record in catalogRecords)
            {
                if (record is FileRecord file && file.Key.ParentID == metadataFolderId)
                    nodes[GetName(file.Key.Name)] = file;
            }

            return nodes;
        }

        /// <summary>
        /// Check if a file is a hard link file, with the file type "hlnk" and the creator "hfs+"
        /// </summary>
        /// <param name="file">File to check</param>
        /// <returns>True if the file is a hard link file, false otherwise</returns>
        private static bool IsHardLink(FileRecord file)
        {
            int typeOffset = 0;
            int creatorOffset = 0;
            return file.FinderInfo.FileType.ReadUInt32BigEndian(ref typeOffset) == Constants.HardLinkFileType
                && file.FinderInfo.Creator.ReadUInt32BigEndian(ref creatorOffset) == Constants.HardLinkCreator;
        }

        #endregion
    }
}
