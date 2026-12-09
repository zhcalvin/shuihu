using System;

namespace Shuihu.Core.AI
{
    /// <summary>
    /// xorshift32 as pure functions on the state value, so AI decisions are reproducible
    /// (replays, tests) and never depend on UnityEngine.Random or System.Random.
    /// </summary>
    public static class DeterministicRandom
    {
        public static uint Next(uint state)
        {
            uint x = state == 0 ? 0x9E3779B9u : state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return x;
        }

        /// <summary>Returns a value in [min, max) and the advanced state.</summary>
        public static (int Value, uint State) Range(uint state, int min, int max)
        {
            if (max <= min) throw new ArgumentException("max must be greater than min");
            uint next = Next(state);
            int value = min + (int)(next % (uint)(max - min));
            return (value, next);
        }

        /// <summary>True with the given percent chance, and the advanced state.</summary>
        public static (bool Value, uint State) Chance(uint state, int percent)
        {
            var (roll, next) = Range(state, 0, 100);
            return (roll < percent, next);
        }
    }
}
