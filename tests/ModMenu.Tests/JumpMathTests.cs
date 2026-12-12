using PcStoreModMenu.Jump;
using Xunit;

namespace ModMenu.Tests
{
    public class JumpMathTests
    {
        [Theory]
        [InlineData(1f, -18f, 6f)]
        [InlineData(5f, -18f, 8.4852814f)]
        [InlineData(0f, -18f, 4.2426407f)]
        [InlineData(1f, 18f, 6f)]
        public void LaunchSpeed_ReachesClampedHeight(float height, float gravity, float expected)
        {
            Assert.Equal(expected, JumpMath.LaunchSpeed(height, gravity), 4);
        }

        [Fact]
        public void LaunchSpeed_IsZeroWithoutGravity()
        {
            Assert.Equal(0f, JumpMath.LaunchSpeed(1f, 0f));
        }
    }
}
