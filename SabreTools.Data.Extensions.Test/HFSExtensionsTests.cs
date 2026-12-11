using System.Linq;
using SabreTools.Data.Models.HFS;
using Xunit;

namespace SabreTools.Data.Extensions.Test
{
    public class HFSExtensionsTests
    {
        [Fact]
        public void GetCatalogRecords_RecordsOfParsedNodes()
        {
            // A leaf node that is not parsed is between the two leaf nodes with records
            var first = new ThreadRecord();
            var second = new FileRecord();
            var third = new DirectoryRecord();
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

            Assert.Equal(new ushort[] { 1, 5, 8 }, actual.Select(e => e.StartBlock));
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

            Assert.Equal(new ushort[] { 1, 5 }, actual.Select(e => e.StartBlock));
        }

        [Theory]
        [InlineData(0, 5608, 1536)]
        [InlineData(100, 5708, 1436)]
        [InlineData(1536, 17896, 3072)]
        [InlineData(4607, 20967, 1)]
        [InlineData(4608, -1, 0)]
        public void GetDataOffset_OffsetInExtents(long forkOffset, long expected, long expectedAvailable)
        {
            // Allocation blocks of 1536 bytes from 1000 + 3 * 512 bytes, the fork in the blocks 2 and 10 to 11
            var volume = new Volume
            {
                VolumeOffset = 1000,
                MasterDirectoryBlock = new MasterDirectoryBlock { AllocationBlockSize = 1536, AllocationBlockStart = 3 },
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
    }
}
