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
        /// The data fork of every file is extracted, then the Finder information and the resource fork of every file and
        /// folder but the root folder with <see cref="HFS.ExtractAppleDouble"/>. A hard link file is extracted with the
        /// data fork, the Finder information and the resource fork of the indirect node file that it refers to, which is
        /// in the metadata folder in the root folder. If the indirect node file is not found, those of the hard link file
        /// are extracted, and the result is false. A symbolic link file, with the file type "slnk" and the creator
        /// "rhap", is extracted as it is stored: a file with the path of its target as its data fork. The contents of a
        /// compressed file, with the owner flag UF_COMPRESSED, are not extracted: they are in its attributes or its
        /// resource fork, which are not read. Its data fork and its Finder information are extracted, and the result is
        /// false.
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

            // The AppleDouble files follow all folders and data forks, so that they don't take the place of a file or a
            // folder of the volume with the same name
            succeeded &= ExtractAppleDoubleFiles(catalogRecords, folders, paths, indirectNodes, includeDebug);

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
        /// Extract the Finder information and the resource forks of the files and the folders to AppleDouble files
        /// </summary>
        /// <param name="catalogRecords">Leaf records of the catalog file</param>
        /// <param name="folders">Parent ID and name of the folders by their ID</param>
        /// <param name="paths">Output paths by folder ID, null for folders that are not reachable</param>
        /// <param name="indirectNodes">Indirect node files in the metadata folder by their name</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if all AppleDouble files were written with their resource forks or are not needed, false otherwise</returns>
        private bool ExtractAppleDoubleFiles(CatalogRecord[] catalogRecords, Dictionary<uint, KeyValuePair<uint, string>> folders, Dictionary<uint, string?> paths, Dictionary<string, FileRecord> indirectNodes, bool includeDebug)
        {
            bool succeeded = true;
            foreach (var record in catalogRecords)
            {
                byte[] finderInfo;
                long resourceForkSize = 0;
                ExtentDescriptor[] resourceExtents = [];
                if (record is FolderRecord folder)
                {
                    finderInfo = HFS.GetFinderInfo(folder.FinderInfo, folder.ExtendedFinderInfo);
                }
                else if (record is FileRecord file)
                {
                    var contents = GetContents(file, indirectNodes);
                    finderInfo = HFS.GetFinderInfo(contents.FinderInfo, contents.ExtendedFinderInfo);

                    // The resource fork of a compressed file holds its compressed contents, not a resource fork
                    if ((contents.Permissions.OwnerFlags & Constants.CompressedOwnerFlag) == 0)
                    {
                        resourceForkSize = (long)Math.Min(contents.ResourceFork.LogicalSize, long.MaxValue);
                        resourceExtents = Model.GetForkExtents(contents.FileID, ForkType.RESOURCE, contents.ResourceFork.Extents);
                    }
                }
                else
                {
                    continue;
                }

                // Entries that are not reachable are not extracted, and the root folder, the output directory, has no parent
                // on the volume
                string? parentPath = HFS.GetDirectoryPath(record.Key.ParentID, folders, paths);
                if (parentPath is not null)
                    succeeded &= HFS.ExtractAppleDouble(_dataSource, _dataSourceLock, finderInfo, resourceForkSize, (long forkOffset, out long available) => Model.GetDataOffset(resourceExtents, forkOffset, out available), parentPath, GetName(record.Key.Name), includeDebug);
            }

            return succeeded;
        }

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

                var contents = GetContents(file, indirectNodes);

                // A size above the largest file size is beyond the extents too
                long size = (long)Math.Min(contents.DataFork.LogicalSize, long.MaxValue);

                string filePath = Path.Combine(folderPath, ISO9660.GetSafeName(GetName(file.Key.Name)));
                var extents = Model.GetForkExtents(contents.FileID, ForkType.DATA, contents.DataFork.Extents);
                bool written = HFS.ExtractFork(_dataSource, _dataSourceLock, [], size, (long forkOffset, out long available) => Model.GetDataOffset(extents, forkOffset, out available), filePath, includeDebug);

                // A hard link file whose indirect node file is not found is extracted with its own data fork
                if (IsHardLink(file) && contents == file)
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
        /// Get the file whose forks and Finder information a file is extracted with
        /// </summary>
        /// <param name="file">File to extract</param>
        /// <param name="indirectNodes">Indirect node files in the metadata folder by their name</param>
        /// <returns>Indirect node file of a hard link file, the file itself for other files and if it is not found</returns>
        private static FileRecord GetContents(FileRecord file, Dictionary<string, FileRecord> indirectNodes)
        {
            // A hard link file has the contents of its indirect node file, whose name is "iNode" and its link reference
            if (IsHardLink(file) && indirectNodes.TryGetValue(Constants.IndirectNodePrefix + file.Permissions.Special.ToString(CultureInfo.InvariantCulture), out var node))
                return node;

            return file;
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
