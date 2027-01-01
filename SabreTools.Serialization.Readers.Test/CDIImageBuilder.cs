using System;
using System.Collections.Generic;
using System.Text;
using SabreTools.Data.Models.CDI;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Serialization.Readers.Test
{
    /// <summary>
    /// Builds a CD-i volume in memory
    /// </summary>
    /// <remarks>
    /// Blocks:
    /// 16 File Structure Volume Descriptor
    /// 17 Terminator Record, or a copy of block 16 with another record type
    /// 18 Terminator Record
    /// 19 path table
    /// 20 root directory
    /// All other blocks are filled with a pattern that is different in each block
    /// </remarks>
    internal sealed class CDIImageBuilder
    {
        public const int BlockSize = 2048;
        public const int SectorSize = 2352;
        public const int PathTableBlock = 19;
        public const uint RootBlock = 20;

        private const FileAttributeFlags ReadAll = FileAttributeFlags.OWNER_READ | FileAttributeFlags.GROUP_READ | FileAttributeFlags.WORLD_READ;

        private readonly byte[] _image;
        private readonly List<byte> _pathTable = [];

        /// <param name="blocks">Number of blocks in the volume</param>
        public CDIImageBuilder(int blocks)
        {
            _image = new byte[blocks * BlockSize];
            for (int i = 0; i < _image.Length; i++)
            {
                _image[i] = (byte)((i / BlockSize * 31) + (i % 251));
            }
        }

        /// <summary>
        /// Add an entry to the path table
        /// </summary>
        public CDIImageBuilder PathTableEntry(string name, uint block, ushort parent = 1)
        {
            byte[] entry = new byte[8 + name.Length + (name.Length % 2)];
            entry[0] = (byte)name.Length;
            int offset = 2;
            entry.WriteBigEndian(ref offset, block);
            entry.WriteBigEndian(ref offset, parent);
            Encoding.ASCII.GetBytes(name).CopyTo(entry, 8);
            _pathTable.AddRange(entry);
            return this;
        }

        /// <summary>
        /// Write a directory of one block, or one block of a longer directory
        /// </summary>
        /// <param name="block">Block to write</param>
        /// <param name="records">Records after those of the directory itself and its parent directory</param>
        /// <param name="size">Size of the directory, 0 for a block that is not its first one</param>
        public CDIImageBuilder Directory(uint block, DirectoryRecord[] records, uint size = BlockSize)
        {
            Array.Clear(_image, (int)block * BlockSize, BlockSize);
            int offset = (int)block * BlockSize;
            if (size != 0)
            {
                Write(ref offset, Record("\0", block, size, FileAttributeFlags.DIRECTORY));

                // On most discs, the second record of the root directory is a copy of the first one
                Write(ref offset, block == RootBlock
                    ? Record("\0", block, size, FileAttributeFlags.DIRECTORY)
                    : Record("\x01", RootBlock, BlockSize, FileAttributeFlags.DIRECTORY));
            }

            foreach (var record in records)
            {
                Write(ref offset, record);
            }

            return this;
        }

        /// <summary>
        /// Create a directory record
        /// </summary>
        public static DirectoryRecord Record(string name, uint block, uint size, FileAttributeFlags attributes = 0)
        {
            return new DirectoryRecord
            {
                FileBlockAddress = block,
                FileSize = size,
                FileName = Encoding.ASCII.GetBytes(name),
                OwnerGroupID = 0x0102,
                OwnerUserID = 0x0304,
                Attributes = ReadAll | attributes,
                FileNumber = 5,
            };
        }

        /// <summary>
        /// Write the disc label and the path table
        /// </summary>
        /// <param name="secondRecordType">Record type of the second record of the disc label</param>
        /// <param name="identifier">Identifier of all records of the disc label</param>
        /// <returns>The volume in blocks of 2048 bytes</returns>
        public byte[] Build(byte secondRecordType = 255, string identifier = "CD-I ")
        {
            WriteLabelHeader(16, 1, identifier);
            Fill(16, 8, 32, "CD-RTOS");
            Fill(16, 40, 32, "TEST DISC");
            WriteUInt32(16, 84, (uint)(_image.Length / BlockSize));
            WriteUInt16(16, 122, 2);
            WriteUInt16(16, 126, 1);
            WriteUInt16(16, 130, BlockSize);
            WriteUInt32(16, 136, (uint)_pathTable.Count);
            WriteUInt32(16, 148, PathTableBlock);
            Fill(16, 190, 128, "ALBUM");
            Fill(16, 318, 128, "PUBLISHER");
            Fill(16, 446, 128, "PREPARER");
            Fill(16, 574, 128, "CMDS/APP");
            Fill(16, 702, 32, "COPYRIGHT");
            Fill(16, 739, 32, "ABSTRACT");
            Fill(16, 776, 32, "BIBLIO");
            Fill(16, 813, 16, "1994050112304599");
            Fill(16, 830, 16, "0000000000000000");
            Fill(16, 847, 16, "0000000000000000");
            Fill(16, 864, 16, "0000000000000000");
            _image[(16 * BlockSize) + 881] = 1;
            if (secondRecordType == 255)
                WriteLabelHeader(17, 255, identifier);
            else
                Array.Copy(_image, 16 * BlockSize, _image, 17 * BlockSize, BlockSize);

            _image[17 * BlockSize] = secondRecordType;
            WriteLabelHeader(18, 255, identifier);

            Array.Clear(_image, PathTableBlock * BlockSize, BlockSize);
            _pathTable.CopyTo(_image, PathTableBlock * BlockSize);
            return _image;
        }

        /// <summary>
        /// Write blocks of 2048 bytes into raw Mode 2 sectors
        /// </summary>
        /// <param name="image">Volume in blocks of 2048 bytes</param>
        /// <param name="form2Sectors">Sectors to write as Form 2, all others are Form 1</param>
        public static byte[] ToRawSectors(byte[] image, params int[] form2Sectors)
        {
            byte[] raw = new byte[image.Length / BlockSize * SectorSize];
            for (int i = 0; i < raw.Length / SectorSize; i++)
            {
                int sector = i * SectorSize;
                for (int j = 1; j <= 10; j++)
                {
                    raw[sector + j] = 0xFF;
                }

                bool form2 = Array.Exists(form2Sectors, s => s == i);
                raw[sector + 15] = 2;
                raw[sector + 16] = 5;
                raw[sector + 18] = (byte)(form2 ? 0x24 : 0x08);
                Array.Copy(raw, sector + 16, raw, sector + 20, 4);
                Array.Copy(image, i * BlockSize, raw, sector + 24, BlockSize);

                // A Form 2 sector holds 276 more bytes
                for (int j = sector + 24 + BlockSize; form2 && j < sector + 2348; j++)
                {
                    raw[j] = 0xF2;
                }
            }

            return raw;
        }

        /// <summary>
        /// Write the addresses of raw sectors and scramble them, as they are recorded on the disc
        /// </summary>
        /// <param name="raw">Raw sectors with a sync pattern</param>
        /// <param name="firstAddress">Address of the first sector, the first block of a volume has the address 150</param>
        public static byte[] ToScrambledSectors(byte[] raw, int firstAddress)
        {
            // Every bit is the exclusive or of the bits 15 and 14 places before it, starting with a one and 14 zeroes
            byte[] bits = new byte[(SectorSize - 12) * 8];
            bits[0] = 1;
            for (int i = 15; i < bits.Length; i++)
            {
                bits[i] = (byte)(bits[i - 15] ^ bits[i - 14]);
            }

            byte[] scrambled = [.. raw];
            for (int i = 0; i < raw.Length / SectorSize; i++)
            {
                int address = firstAddress + i;
                scrambled[(i * SectorSize) + 12] = ToBCD(address / 4500);
                scrambled[(i * SectorSize) + 13] = ToBCD(address / 75 % 60);
                scrambled[(i * SectorSize) + 14] = ToBCD(address % 75);
                for (int j = 0; j < bits.Length; j++)
                {
                    scrambled[(i * SectorSize) + 12 + (j / 8)] ^= (byte)(bits[j] << (j % 8));
                }
            }

            return scrambled;
        }

        private static byte ToBCD(int value) => (byte)((value / 10 * 16) + (value % 10));

        private void Write(ref int offset, DirectoryRecord record)
        {
            int start = offset;
            int length = 43 + record.FileName.Length;
            if (length % 2 != 0)
                length++;

            _image[start] = (byte)length;
            _image[start + 1] = record.ExtendedAttributeRecordLength;
            WriteUInt32(0, start + 6, record.FileBlockAddress);
            WriteUInt32(0, start + 14, record.FileSize);
            new byte[] { 94, 5, 1, 12, 30, 45 }.CopyTo(_image, start + 18);
            _image[start + 26] = record.FileUnitSize;
            _image[start + 27] = record.InterleaveGapSize;
            _image[start + 32] = (byte)record.FileName.Length;
            record.FileName.CopyTo(_image, start + 33);
            WriteUInt16(0, start + length - 10, record.OwnerGroupID);
            WriteUInt16(0, start + length - 8, record.OwnerUserID);
            WriteUInt16(0, start + length - 6, (ushort)record.Attributes);
            _image[start + length - 2] = record.FileNumber;
            offset += length;
        }

        private void WriteLabelHeader(int block, byte type, string identifier)
        {
            Array.Clear(_image, block * BlockSize, BlockSize);
            _image[block * BlockSize] = type;
            Encoding.ASCII.GetBytes($"{identifier}\x01").CopyTo(_image, (block * BlockSize) + 1);
        }

        private void Fill(int block, int offset, int length, string text)
            => Encoding.ASCII.GetBytes(text.PadRight(length)).CopyTo(_image, (block * BlockSize) + offset);

        private void WriteUInt16(int block, int offset, ushort value)
        {
            int position = (block * BlockSize) + offset;
            _image.WriteBigEndian(ref position, value);
        }

        private void WriteUInt32(int block, int offset, uint value)
        {
            int position = (block * BlockSize) + offset;
            _image.WriteBigEndian(ref position, value);
        }
    }
}
