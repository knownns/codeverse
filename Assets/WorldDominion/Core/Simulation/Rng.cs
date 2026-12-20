using System;
using System.Collections.Generic;

namespace WorldDominion.Core.Simulation
{
    /// <summary>
    /// Deterministik təsadüfi ədəd generatoru (xorshift64*).
    /// Vəziyyəti saxlanılır, eyni toxum eyni nəticəni verir —
    /// gələcək şəbəkə rejimində sinxronizasiya üçün vacibdir.
    /// </summary>
    public class Rng
    {
        ulong _s;

        public Rng(long seed)
        {
            _s = (ulong)seed;
            if (_s == 0) _s = 0x9E3779B97F4A7C15UL;
        }

        public long State { get { return (long)_s; } }

        public ulong NextULong()
        {
            _s ^= _s >> 12;
            _s ^= _s << 25;
            _s ^= _s >> 27;
            return _s * 2685821657736338717UL;
        }

        /// <summary>[0,1)</summary>
        public double NextDouble() { return (NextULong() >> 11) * (1.0 / 9007199254740992.0); }

        /// <summary>[min, max)</summary>
        public int Range(int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(NextULong() % (ulong)(max - min));
        }

        public float Range(float min, float max) { return min + (float)NextDouble() * (max - min); }

        public bool Chance(double p) { return NextDouble() < p; }

        public T Pick<T>(IList<T> list) { return list[Range(0, list.Count)]; }

        /// <summary>Normal paylanmaya yaxın (üç təsadüfi ədədin ortası).</summary>
        public int Trait(int mean, int spread)
        {
            double v = (NextDouble() + NextDouble() + NextDouble()) / 3.0;
            int r = (int)Math.Round(mean + (v - 0.5) * 2 * spread);
            return Math.Max(0, Math.Min(100, r));
        }

        public int WeightedIndex(IList<float> weights)
        {
            float total = 0;
            for (int i = 0; i < weights.Count; i++) total += Math.Max(0, weights[i]);
            if (total <= 0) return -1;
            double r = NextDouble() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                r -= Math.Max(0, weights[i]);
                if (r < 0) return i;
            }
            return weights.Count - 1;
        }
    }
}
