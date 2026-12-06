using GamblersParadise.Core;
using NUnit.Framework;

namespace GamblersParadise.Tests
{
    public class StatBlockTests
    {
        [Test]
        public void UnsetStat_UsesDefault()
        {
            var block = new StatBlock();
            Assert.AreEqual(StatDefaults.Get(StatType.MaxHealth), block.Get(StatType.MaxHealth));
        }

        [Test]
        public void Modifiers_CombineFlatThenPercentAddThenPercentMult()
        {
            var block = new StatBlock();
            block.SetBase(StatType.Damage, 10f);
            block.AddModifier(new StatModifier(StatType.Damage, ModifierKind.Flat, 5f));
            block.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentAdd, 0.5f));
            block.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentAdd, 0.5f));
            block.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentMult, 1f));

            // (10 + 5) * (1 + 0.5 + 0.5) * (1 + 1) = 60
            Assert.AreEqual(60f, block.Get(StatType.Damage), 0.0001f);
        }

        [Test]
        public void RemoveAllFromSource_OnlyRemovesThatSource()
        {
            var block = new StatBlock();
            object cardA = new object(), cardB = new object();
            block.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.Flat, 50f, cardA));
            block.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.Flat, 25f, cardB));

            int removed = block.RemoveAllFromSource(cardA);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(StatDefaults.Get(StatType.MaxHealth) + 25f, block.Get(StatType.MaxHealth), 0.0001f);
        }

        [Test]
        public void Changed_FiresForModifiedStat()
        {
            var block = new StatBlock();
            StatType? changed = null;
            block.Changed += s => changed = s;

            block.AddModifier(new StatModifier(StatType.Luck, ModifierKind.Flat, 1f));

            Assert.AreEqual(StatType.Luck, changed);
        }

        [Test]
        public void Values_AreClamped()
        {
            var block = new StatBlock();
            block.AddModifier(new StatModifier(StatType.CooldownReduction, ModifierKind.Flat, 5f));
            block.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.PercentMult, -1f));

            Assert.AreEqual(0.9f, block.Get(StatType.CooldownReduction), 0.0001f);
            Assert.AreEqual(1f, block.Get(StatType.MaxHealth), 0.0001f);
        }
    }
}
