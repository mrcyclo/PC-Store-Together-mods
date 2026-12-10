using System;

namespace PcStoreModMenu.AutoPrice
{
    internal static class PriceRule
    {
        public const int MinMarkup = -50;
        public const int MaxMarkup = 500;

        private const long MinCents = 1;
        private const long MaxCents = 100_000_000;

        // Same math as the game's price dialog: quick chips truncate toward zero, Round up ceils to whole dollars.
        public static int Compute(int baseCents, int markupPercent, bool roundUp)
        {
            long cents = baseCents + (long)baseCents * markupPercent / 100;
            cents = Math.Clamp(cents, MinCents, MaxCents);

            if (roundUp)
            {
                cents = Math.Clamp((cents + 99) / 100 * 100, 100, MaxCents);
            }

            return (int)cents;
        }
    }
}
