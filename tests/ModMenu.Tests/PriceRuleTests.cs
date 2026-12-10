using PcStoreModMenu.AutoPrice;
using Xunit;

namespace ModMenu.Tests
{
    public sealed class PriceRuleTests
    {
        [Theory]
        [InlineData(12000, 10, false, 13200)]
        [InlineData(1999, 0, false, 1999)]
        [InlineData(1999, -50, false, 1000)]
        [InlineData(1999, 0, true, 2000)]
        [InlineData(50, 0, true, 100)]
        [InlineData(0, 20, false, 1)]
        [InlineData(99_999_999, 500, false, 100_000_000)]
        [InlineData(int.MaxValue, 500, true, 100_000_000)]
        public void Compute_AppliesMarkupRoundingAndLimits(int baseCents, int markup, bool roundUp, int expected)
        {
            Assert.Equal(expected, PriceRule.Compute(baseCents, markup, roundUp));
        }
    }
}
