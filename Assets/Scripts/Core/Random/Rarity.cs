using System;

namespace GamblersParadise.Core
{
    public enum Rarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Legendary = 3,
    }

    /// <summary>
    /// How Luck changes odds. Positive luck multiplies the weight of rarer outcomes; negative luck
    /// shrinks them. Luck 0 leaves weights unchanged.
    /// </summary>
    public static class LuckModel
    {
        /// <summary>Weight multiplier per rarity tier for each point of luck.</summary>
        public const float PerPointPerTier = 0.25f;

        public static float RarityMultiplier(Rarity rarity, float luck)
        {
            float perTier = Math.Max(0.1f, 1f + PerPointPerTier * luck);
            return (float)Math.Pow(perTier, (int)rarity);
        }

        /// <summary>
        /// Weight for a "bad" outcome (e.g. a slot machine paying nothing). Each point of luck
        /// shrinks it, down to a quarter of the original.
        /// </summary>
        public static float BadOutcomeMultiplier(float luck)
        {
            return Math.Max(0.25f, 1f - 0.1f * luck);
        }
    }
}
