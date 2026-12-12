using System.Linq;
using PcStoreModMenu.AutoScrew;
using Xunit;

namespace ModMenu.Tests
{
    public class FastenerMaskTests
    {
        [Fact]
        public void Missing_ListsBitsNotYetFitted()
        {
            Assert.Equal(new[] { 1, 3 }, FastenerMask.Missing(0b1111, 0b0101).ToArray());
        }

        [Fact]
        public void EmptyFullMask_GivesNothing()
        {
            Assert.Empty(FastenerMask.Missing(0, 0b11));
        }

        [Fact]
        public void BitsOutsideFullMask_AreIgnored()
        {
            Assert.Equal(new[] { 1 }, FastenerMask.Missing(0b0011, 0b1101).ToArray());
        }
    }
}
