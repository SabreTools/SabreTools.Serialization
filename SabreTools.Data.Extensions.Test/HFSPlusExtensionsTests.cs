using System.Linq;
using SabreTools.Data.Models.HFSPlus;
using Xunit;
using ForkType = SabreTools.Data.Models.HFS.ForkType;
using GenericNode = SabreTools.Data.Models.HFS.GenericNode;

namespace SabreTools.Data.Extensions.Test
{
    public class HFSPlusExtensionsTests
    {
        [Fact]
        public void GetCatalogRecords_RecordsOfParsedNodes()
        {
            // A leaf node that is not parsed is between the two leaf nodes with records
            var first = new ThreadRecord();
            var second = new FileRecord();
            var third = new FolderRecord();
            var volume = new Volume
            {
                CatalogLeafNodes =
                [
                    new CatalogLeafNode { Records = [first, second] },
                    new GenericNode(),
                    new CatalogLeafNode { Records = [third] },
                ],
            };

            var actual = volume.GetCatalogRecords();

            Assert.Equal(new CatalogRecord[] { first, second, third }, actual);
        }

        [Fact]
        public void GetExtentsRecords_RecordsOfParsedNodes()
        {
            // A leaf node that is not parsed is between the two leaf nodes with records
            var first = new ExtentsRecord();
            var second = new ExtentsRecord();
            var third = new ExtentsRecord();
            var volume = new Volume
            {
                ExtentsLeafNodes =
                [
                    new ExtentsLeafNode { Records = [first, second] },
                    new GenericNode(),
                    new ExtentsLeafNode { Records = [third] },
                ],
            };

            var actual = volume.GetExtentsRecords();

            Assert.Equal(new[] { first, second, third }, actual);
        }

        [Fact]
        public void GetForkExtents_RecordsOfForkAppended()
        {
            // The records of the fork are in two leaf nodes, with a leaf node that is not parsed between them
            var volume = new Volume
            {
                ExtentsLeafNodes =
                [
                    new ExtentsLeafNode
                    {
                        Records =
                        [
                            new ExtentsRecord { FileID = 20, ForkType = ForkType.DATA, StartBlock = 2, Extents = [new ExtentDescriptor { StartBlock = 5, BlockCount = 1 }] },
                            new ExtentsRecord { FileID = 20, ForkType = ForkType.RESOURCE, StartBlock = 2, Extents = [new ExtentDescriptor { StartBlock = 6, BlockCount = 1 }] },
                        ],
                    },
                    new GenericNode(),
                    new ExtentsLeafNode
                    {
                        Records =
                        [
                            new ExtentsRecord { FileID = 21, ForkType = ForkType.DATA, StartBlock = 2, Extents = [new ExtentDescriptor { StartBlock = 7, BlockCount = 1 }] },
                            new ExtentsRecord { FileID = 20, ForkType = ForkType.DATA, StartBlock = 3, Extents = [new ExtentDescriptor { StartBlock = 8, BlockCount = 2 }] },
                        ],
                    },
                ],
            };

            ExtentDescriptor[] firstExtents = [new ExtentDescriptor { StartBlock = 1, BlockCount = 2 }];

            var actual = volume.GetForkExtents(20, ForkType.DATA, firstExtents);

            Assert.Equal(new uint[] { 1, 5, 8 }, actual.Select(e => e.StartBlock));
        }

        [Fact]
        public void GetForkExtents_RecordAfterGap_NotAppended()
        {
            // The record of the fork for its blocks 3 and 4 is in a leaf node that is not parsed
            var volume = new Volume
            {
                ExtentsLeafNodes =
                [
                    new ExtentsLeafNode
                    {
                        Records = [new ExtentsRecord { FileID = 20, ForkType = ForkType.DATA, StartBlock = 2, Extents = [new ExtentDescriptor { StartBlock = 5, BlockCount = 1 }] }],
                    },
                    new GenericNode(),
                    new ExtentsLeafNode
                    {
                        Records = [new ExtentsRecord { FileID = 20, ForkType = ForkType.DATA, StartBlock = 5, Extents = [new ExtentDescriptor { StartBlock = 8, BlockCount = 2 }] }],
                    },
                ],
            };

            ExtentDescriptor[] firstExtents = [new ExtentDescriptor { StartBlock = 1, BlockCount = 2 }];

            var actual = volume.GetForkExtents(20, ForkType.DATA, firstExtents);

            Assert.Equal(new uint[] { 1, 5 }, actual.Select(e => e.StartBlock));
        }

        [Fact]
        public void GetForkExtents_BlockCountsAboveUInt32_RecordNotAppended()
        {
            // The extents have 4294967297 blocks, which a sum of 32 bits would wrap to 1, the start block of the record
            var volume = new Volume
            {
                ExtentsLeafNodes =
                [
                    new ExtentsLeafNode
                    {
                        Records = [new ExtentsRecord { FileID = 20, ForkType = ForkType.DATA, StartBlock = 1, Extents = [new ExtentDescriptor { StartBlock = 9, BlockCount = 1 }] }],
                    },
                ],
            };

            ExtentDescriptor[] firstExtents =
            [
                new ExtentDescriptor { StartBlock = 0, BlockCount = uint.MaxValue },
                new ExtentDescriptor { StartBlock = 5, BlockCount = 2 },
            ];

            var actual = volume.GetForkExtents(20, ForkType.DATA, firstExtents);

            Assert.Equal(new uint[] { 0, 5 }, actual.Select(e => e.StartBlock));
        }

        [Theory]
        [InlineData(0, 9192, 4096)]
        [InlineData(100, 9292, 3996)]
        [InlineData(4096, 41960, 8192)]
        [InlineData(12287, 50151, 1)]
        [InlineData(12288, -1, 0)]
        public void GetDataOffset_OffsetInExtents(long forkOffset, long expected, long expectedAvailable)
        {
            // Allocation blocks of 4096 bytes from the start of the volume at 1000, the fork in the blocks 2 and 10 to 11
            var volume = new Volume
            {
                VolumeOffset = 1000,
                VolumeHeader = new VolumeHeader { BlockSize = 4096 },
            };

            ExtentDescriptor[] extents =
            [
                new ExtentDescriptor { StartBlock = 2, BlockCount = 1 },
                new ExtentDescriptor { StartBlock = 10, BlockCount = 2 },
            ];

            long actual = volume.GetDataOffset(extents, forkOffset, out long available);

            Assert.Equal(expected, actual);
            Assert.Equal(expectedAvailable, available);
        }

        [Fact]
        public void GetDataOffset_ExtentAbove4GiB_OffsetInExtent()
        {
            // The extent has 1048577 blocks of 4096 bytes, 4 GiB and one block, which 32 bits would wrap to one block
            var volume = new Volume
            {
                VolumeOffset = 1000,
                VolumeHeader = new VolumeHeader { BlockSize = 4096 },
            };

            ExtentDescriptor[] extents = [new ExtentDescriptor { StartBlock = 2, BlockCount = 1048577 }];

            long actual = volume.GetDataOffset(extents, 5000, out long available);

            Assert.Equal(1000 + (2 * 4096L) + 5000, actual);
            Assert.Equal((1048577 * 4096L) - 5000, available);
        }

        [Fact]
        public void GetDataOffset_StartBlockAbove4GiB_OffsetFromStartBlock()
        {
            // The extent starts at 4 GiB and one block, which 32 bits would wrap to one block
            var volume = new Volume
            {
                VolumeOffset = 1000,
                VolumeHeader = new VolumeHeader { BlockSize = 4096 },
            };

            ExtentDescriptor[] extents = [new ExtentDescriptor { StartBlock = 1048577, BlockCount = 2 }];

            long actual = volume.GetDataOffset(extents, 100, out long available);

            Assert.Equal(1000 + (1048577 * 4096L) + 100, actual);
            Assert.Equal((2 * 4096L) - 100, available);
        }
    }
}
