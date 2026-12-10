using PcStoreModMenu.AutoCheckout;
using Xunit;

namespace ModMenu.Tests
{
    public sealed class ActionGateTests
    {
        [Fact]
        public void CanAct_WaitsForVersionChangeOrTimeout()
        {
            var gate = new ActionGate(1f);
            Assert.True(gate.CanAct(7, 10, 0f));

            gate.Sent(7, 10, 0f);

            Assert.False(gate.CanAct(7, 10, 0.5f));
            Assert.True(gate.CanAct(7, 11, 0.5f));
            Assert.True(gate.CanAct(7, 10, 1f));
            Assert.True(gate.CanAct(8, 10, 0.5f));
        }

        [Fact]
        public void Forget_ClearsTheWait()
        {
            var gate = new ActionGate(1f);
            gate.Sent(7, 10, 0f);

            gate.Forget(7);

            Assert.True(gate.CanAct(7, 10, 0.5f));
        }
    }
}
