using PcStoreModMenu.AutoCheckout;
using Xunit;

namespace ModMenu.Tests
{
    public sealed class ChangePlannerTests
    {
        private static readonly Piece[] Usd =
        {
            new Piece(1, 1),
            new Piece(2, 5),
            new Piece(3, 25),
            new Piece(4, 100),
            new Piece(5, 500),
            new Piece(6, 2000),
        };

        [Theory]
        [InlineData(2600, 6)]
        [InlineData(1999, 5)]
        [InlineData(1, 1)]
        [InlineData(0, 0)]
        [InlineData(-5, 0)]
        public void NextPiece_PicksLargestThatFits(int remaining, int expected)
        {
            Assert.Equal(expected, ChangePlanner.NextPiece(remaining, Usd, id => true));
        }

        [Fact]
        public void NextPiece_FallsBackWhenRefused()
        {
            Assert.Equal(5, ChangePlanner.NextPiece(2600, Usd, id => id != 6));
            Assert.Equal(0, ChangePlanner.NextPiece(2600, Usd, id => false));
        }

        [Fact]
        public void NextPiece_HandlesUnsortedPieces()
        {
            var pieces = new[] { new Piece(6, 2000), new Piece(4, 100) };

            Assert.Equal(4, ChangePlanner.NextPiece(150, pieces, id => true));
        }
    }
}
