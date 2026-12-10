using System;
using System.Collections.Generic;

namespace PcStoreModMenu.AutoCheckout
{
    internal readonly struct Piece
    {
        public Piece(int id, int valueCents)
        {
            Id = id;
            ValueCents = valueCents;
        }

        public int Id { get; }

        public int ValueCents { get; }
    }

    internal static class ChangePlanner
    {
        // Largest note or coin that does not exceed the remaining change and that the register accepts.
        // Returns 0 when nothing fits, so change is never overpaid.
        public static int NextPiece(int remainingCents, IReadOnlyList<Piece> pieces, Func<int, bool> canGive)
        {
            if (remainingCents <= 0) return 0;

            var refused = new HashSet<int>();
            while (true)
            {
                int bestId = 0;
                int bestValue = 0;
                foreach (var piece in pieces)
                {
                    bool fits = piece.ValueCents > 0 && piece.ValueCents <= remainingCents;
                    if (!fits || piece.ValueCents <= bestValue || refused.Contains(piece.Id)) continue;

                    bestId = piece.Id;
                    bestValue = piece.ValueCents;
                }

                if (bestId == 0 || canGive(bestId)) return bestId;

                refused.Add(bestId);
            }
        }
    }
}
