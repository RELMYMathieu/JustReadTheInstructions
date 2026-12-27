using System;

// Well well... welcome back!!

namespace JustReadTheInstructions
{
    internal readonly struct FovRange
    {
        public const float Narrowest = 0.25f;
        public const float Widest = 120f;

        public readonly float Min;
        public readonly float Max;

        private FovRange(float min, float max)
        {
            Min = min;
            Max = max;
        }

        public bool IsFixed => Max <= Min;

        public float Clamp(float fov) => Math.Min(Math.Max(fov, Min), Max);

        public static FovRange Of(float partMin, float partMax, bool unlocked)
        {
            bool partHasBounds = partMax >= Narrowest && partMax >= partMin;
            return unlocked || !partHasBounds
                ? new FovRange(Narrowest, Math.Max(partMax, Widest))
                : new FovRange(Math.Max(partMin, Narrowest), partMax);
        }
    }
}
