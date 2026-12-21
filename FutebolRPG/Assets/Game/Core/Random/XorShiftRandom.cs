using System;

namespace Game.Core
{
    /// <summary>Gerador xorshift128+ com semente e estado salvável.</summary>
    public class XorShiftRandom : IRandom
    {
        private ulong _s0;
        private ulong _s1;

        public XorShiftRandom(ulong seed)
        {
            // splitmix64 espalha a semente; assim a semente 0 não gera estado zerado.
            ulong x = seed;
            _s0 = SplitMix64(ref x);
            _s1 = SplitMix64(ref x);
            if (_s0 == 0 && _s1 == 0) _s1 = 1;
        }

        private static ulong SplitMix64(ref ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                ulong z = x;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        private ulong NextUInt64()
        {
            unchecked
            {
                ulong x = _s0;
                ulong y = _s1;
                _s0 = y;
                x ^= x << 23;
                _s1 = x ^ y ^ (x >> 17) ^ (y >> 26);
                return _s1 + y;
            }
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentException("maxExclusive deve ser maior que minInclusive.");
            ulong range = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)(NextUInt64() % range));
        }

        public double NextDouble()
        {
            // 53 bits aleatórios -> [0, 1)
            return (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
        }

        public RandomState GetState() { return new RandomState { S0 = _s0, S1 = _s1 }; }

        public void SetState(RandomState s)
        {
            _s0 = s.S0;
            _s1 = s.S1;
            if (_s0 == 0 && _s1 == 0) _s1 = 1;
        }
    }
}
