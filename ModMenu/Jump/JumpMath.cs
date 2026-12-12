using System;

namespace PcStoreModMenu.Jump
{
    internal static class JumpMath
    {
        public const float MinHeight = 0.5f;
        public const float MaxHeight = 2f;

        // Upward speed that peaks at the given height under the given gravity (either sign).
        public static float LaunchSpeed(float height, float gravity)
        {
            float clamped = Math.Min(MaxHeight, Math.Max(MinHeight, height));
            return (float)Math.Sqrt(2.0 * Math.Abs(gravity) * clamped);
        }
    }
}
