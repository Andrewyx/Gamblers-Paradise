using System;
using System.Collections.Generic;
using System.Linq;
using GamblersParadise.Core;
using NUnit.Framework;

namespace GamblersParadise.Tests
{
    public class WeightedPickerTests
    {
        [Test]
        public void PickIndex_NeverPicksZeroWeight()
        {
            var rng = new Random(1);
            var weights = new[] { 0f, 1f, 0f };
            for (int i = 0; i < 200; i++)
                Assert.AreEqual(1, WeightedPicker.PickIndex(weights, rng));
        }

        [Test]
        public void PickIndex_AllZero_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, WeightedPicker.PickIndex(new[] { 0f, 0f }, new Random(1)));
        }

        [Test]
        public void PickDistinct_ReturnsUniqueItems_AndIsDeterministic()
        {
            var items = Enumerable.Range(0, 10).ToList();
            List<int> first = WeightedPicker.PickDistinct(items, _ => 1f, 3, new Random(42));
            List<int> second = WeightedPicker.PickDistinct(items, _ => 1f, 3, new Random(42));

            Assert.AreEqual(3, first.Distinct().Count());
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void PickDistinct_RequestMoreThanAvailable_ReturnsAll()
        {
            var items = new List<string> { "a", "b" };
            Assert.AreEqual(2, WeightedPicker.PickDistinct(items, _ => 1f, 3, new Random(1)).Count);
        }

        [Test]
        public void SpendBudget_NeverExceedsBudget()
        {
            var costs = new List<float> { 3f, 5f, 8f };
            List<float> picked = WeightedPicker.SpendBudget(costs, c => c, _ => 1f, 20f, 100, new Random(7));

            Assert.LessOrEqual(picked.Sum(), 20f);
            Assert.Greater(picked.Count, 0);
        }

        [Test]
        public void Luck_ShiftsOddsTowardRarerTiers()
        {
            Assert.AreEqual(1f, LuckModel.RarityMultiplier(Rarity.Legendary, 0f), 0.0001f);
            Assert.Greater(LuckModel.RarityMultiplier(Rarity.Legendary, 4f), LuckModel.RarityMultiplier(Rarity.Uncommon, 4f));
            Assert.Less(LuckModel.RarityMultiplier(Rarity.Rare, -2f), 1f);

            // Over many draws, high luck yields more rare picks than no luck.
            var rarities = new List<Rarity> { Rarity.Common, Rarity.Rare };
            int RareCount(float luck)
            {
                var rng = new Random(3);
                int count = 0;
                for (int i = 0; i < 2000; i++)
                    if (WeightedPicker.Pick(rarities, r => LuckModel.RarityMultiplier(r, luck), rng) == Rarity.Rare) count++;
                return count;
            }
            Assert.Greater(RareCount(4f), RareCount(0f));
        }
    }
}
