using System.Collections.Generic;

namespace PcStoreModMenu.AutoScrew
{
    // A slot's fastener state is a bit mask: bit i set means fastener i is fully in.
    internal static class FastenerMask
    {
        public static IEnumerable<int> Missing(int full, int current)
        {
            int mask = full & ~current;
            for (int i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    yield return i;
                }
            }
        }
    }
}
