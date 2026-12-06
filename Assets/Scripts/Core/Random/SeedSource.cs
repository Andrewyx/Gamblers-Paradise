using System;

namespace GamblersParadise.Core
{
    /// <summary>
    /// Hands out independently seeded <see cref="Random"/> instances. Seeding each object with
    /// <c>Environment.TickCount</c> gives objects created in the same tick identical rolls; drawing
    /// seeds from one shared generator avoids that. For non-deterministic, server-side gameplay rolls.
    /// </summary>
    public static class SeedSource
    {
        private static readonly Random Seeds = new Random();

        public static Random Create() => new Random(Seeds.Next());
    }
}
