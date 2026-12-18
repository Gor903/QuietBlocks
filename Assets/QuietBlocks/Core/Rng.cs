using System;

namespace QuietBlocks.Core
{
    // Логика не знает про генератор, поэтому тесты подставляют свой
    public interface IRng
    {
        double NextDouble();
    }

    public sealed class SystemRng : IRng
    {
        readonly Random random;

        public SystemRng() { random = new Random(); }
        public SystemRng(int seed) { random = new Random(seed); }

        public double NextDouble() => random.NextDouble();
    }

    // Детерминированный mulberry32, тот же, что в тестах веб-версии
    public sealed class Mulberry32 : IRng
    {
        uint state;

        public Mulberry32(uint seed) { state = seed; }

        public double NextDouble()
        {
            unchecked
            {
                state += 0x6d2b79f5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}
