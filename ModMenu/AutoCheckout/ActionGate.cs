using System.Collections.Generic;

namespace PcStoreModMenu.AutoCheckout
{
    // Holds back a new action for a key until its state version changes or the timeout passes, so a request
    // is never repeated before the previous one has replicated.
    internal sealed class ActionGate
    {
        private readonly float timeoutSeconds;
        private readonly Dictionary<int, (int Version, float At)> sent = new Dictionary<int, (int, float)>();

        public ActionGate(float timeoutSeconds)
        {
            this.timeoutSeconds = timeoutSeconds;
        }

        public bool CanAct(int key, int version, float now)
        {
            if (!sent.TryGetValue(key, out var last)) return true;

            return last.Version != version || now - last.At >= timeoutSeconds;
        }

        public void Sent(int key, int version, float now)
        {
            sent[key] = (version, now);
        }

        public void Forget(int key)
        {
            sent.Remove(key);
        }
    }
}
