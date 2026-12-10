using System;
using System.Collections.Generic;

namespace PcStoreModMenu.AutoPrice
{
    internal sealed class PendingRequests
    {
        private readonly float timeoutSeconds;
        private readonly Dictionary<int, float> markedAt = new Dictionary<int, float>();
        private readonly List<int> scratch = new List<int>();

        public PendingRequests(float timeoutSeconds)
        {
            this.timeoutSeconds = timeoutSeconds;
        }

        public int Count => markedAt.Count;

        public bool IsPending(int partId, float now)
        {
            return markedAt.TryGetValue(partId, out var at) && now - at < timeoutSeconds;
        }

        public bool AnyPending(float now)
        {
            foreach (var at in markedAt.Values)
            {
                if (now - at < timeoutSeconds) return true;
            }

            return false;
        }

        public void Mark(int partId, float now)
        {
            markedAt[partId] = now;
        }

        public void Resolve(Func<int, bool> isDone)
        {
            scratch.Clear();
            foreach (var partId in markedAt.Keys)
            {
                if (isDone(partId))
                {
                    scratch.Add(partId);
                }
            }

            foreach (var partId in scratch)
            {
                markedAt.Remove(partId);
            }
        }

        public void Clear()
        {
            markedAt.Clear();
        }
    }
}
