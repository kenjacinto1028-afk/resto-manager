using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The one random-number generator of the game. It is "seeded": the same starting number always
    /// gives the same sequence, and the current position (State) is stored in saves, so a loaded game
    /// plays out exactly the same way. Nothing else in Core may use System.Random.
    /// </summary>
    public sealed class Rng
    {
        private uint _state;

        public Rng(uint seed) { _state = seed; }

        /// <summary>The number to store in a save file.</summary>
        public uint State { get { return _state; } set { _state = value; } }

        private uint NextUInt()
        {
            unchecked
            {
                // SplitMix32: tiny, fast, and good enough for a game.
                _state += 0x9E3779B9u;
                uint z = _state;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                return z ^ (z >> 16);
            }
        }

        /// <summary>A number from 0 (included) to 1 (not included).</summary>
        public double NextDouble() { return NextUInt() / 4294967296.0; }

        /// <summary>A number from a to b.</summary>
        public double Range(double a, double b) { return a + NextDouble() * (b - a); }

        /// <summary>True with probability p (0..1).</summary>
        public bool Chance(double p) { return NextDouble() < p; }

        /// <summary>A whole number from a to b, both included.</summary>
        public int Int(int a, int b) { return a + (int)(NextDouble() * (b - a + 1)); }

        /// <summary>A random element of a list.</summary>
        public T Pick<T>(IList<T> list) { return list[(int)(NextDouble() * list.Count)]; }
    }
}
