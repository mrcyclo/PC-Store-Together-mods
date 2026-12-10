using PcStoreModMenu.AutoPrice;
using Xunit;

namespace ModMenu.Tests
{
    public sealed class PendingRequestsTests
    {
        [Fact]
        public void Mark_ExpiresAfterTimeout()
        {
            var pending = new PendingRequests(5f);
            pending.Mark(42, 0f);

            Assert.True(pending.IsPending(42, 4.9f));
            Assert.False(pending.IsPending(42, 5f));
            Assert.False(pending.IsPending(7, 0f));
        }

        [Fact]
        public void AnyPending_IgnoresExpiredEntries()
        {
            var pending = new PendingRequests(5f);
            Assert.False(pending.AnyPending(0f));

            pending.Mark(42, 0f);

            Assert.True(pending.AnyPending(4.9f));
            Assert.False(pending.AnyPending(5f));
        }

        [Fact]
        public void Resolve_RemovesDoneEntries_AndClearEmpties()
        {
            var pending = new PendingRequests(5f);
            pending.Mark(42, 0f);
            pending.Mark(7, 1f);

            pending.Resolve(id => id == 7);

            Assert.Equal(1, pending.Count);
            Assert.False(pending.IsPending(7, 1f));

            pending.Clear();

            Assert.Equal(0, pending.Count);
        }
    }
}
