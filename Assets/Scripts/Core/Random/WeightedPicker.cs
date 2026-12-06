using System;
using System.Collections.Generic;

namespace GamblersParadise.Core
{
    /// <summary>Seeded weighted random selection. Used for card offers, loot and enemy waves.</summary>
    public static class WeightedPicker
    {
        /// <summary>Returns an index chosen in proportion to its weight, or -1 if every weight is zero.</summary>
        public static int PickIndex(IReadOnlyList<float> weights, Random rng)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
                if (weights[i] > 0f) total += weights[i];
            if (total <= 0f) return -1;

            double roll = rng.NextDouble() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                roll -= weights[i];
                if (roll < 0) return i;
            }
            // Floating point rounding: fall back to the last positive weight.
            for (int i = weights.Count - 1; i >= 0; i--)
                if (weights[i] > 0f) return i;
            return -1;
        }

        public static T Pick<T>(IReadOnlyList<T> items, Func<T, float> weight, Random rng)
        {
            var weights = new float[items.Count];
            for (int i = 0; i < items.Count; i++) weights[i] = weight(items[i]);
            int index = PickIndex(weights, rng);
            return index < 0 ? default : items[index];
        }

        /// <summary>Draws up to <paramref name="count"/> different items without replacement.</summary>
        public static List<T> PickDistinct<T>(IReadOnlyList<T> items, Func<T, float> weight, int count, Random rng)
        {
            var remaining = new List<T>(items);
            var weights = new List<float>(items.Count);
            foreach (T item in remaining) weights.Add(weight(item));

            var result = new List<T>(count);
            while (result.Count < count && remaining.Count > 0)
            {
                int index = PickIndex(weights, rng);
                if (index < 0) break;
                result.Add(remaining[index]);
                remaining.RemoveAt(index);
                weights.RemoveAt(index);
            }
            return result;
        }

        /// <summary>
        /// Spends a budget on weighted, costed items (e.g. a director buying enemies). Each pick only
        /// considers items it can still afford. Stops when nothing is affordable or <paramref name="maxPicks"/> is reached.
        /// </summary>
        public static List<T> SpendBudget<T>(IReadOnlyList<T> items, Func<T, float> cost, Func<T, float> weight,
            float budget, int maxPicks, Random rng)
        {
            var result = new List<T>();
            var affordable = new List<T>();
            while (result.Count < maxPicks)
            {
                affordable.Clear();
                foreach (T item in items)
                    if (cost(item) > 0f && cost(item) <= budget) affordable.Add(item);
                if (affordable.Count == 0) break;

                T picked = Pick(affordable, weight, rng);
                if (picked == null) break;
                result.Add(picked);
                budget -= cost(picked);
            }
            return result;
        }
    }
}
