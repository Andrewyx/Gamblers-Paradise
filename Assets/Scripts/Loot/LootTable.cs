using System;
using System.Collections.Generic;
using GamblersParadise.Core;
using GamblersParadise.Player;
using UnityEngine;

namespace GamblersParadise.Loot
{
    public enum LootRewardType
    {
        /// <summary>The house wins. Luck makes this less likely.</summary>
        Nothing = 0,
        Chips = 1,
        Xp = 2,
        /// <summary>Amount is a fraction of max health.</summary>
        Heal = 3,
        /// <summary>A pick-1-of-3 tarot card offer.</summary>
        CardOffer = 4,
    }

    [Serializable]
    public class LootEntry
    {
        public string label = "Reward";
        public LootRewardType type = LootRewardType.Chips;
        [Min(0f)] public float weight = 1f;
        [Tooltip("Chips/XP amount, or heal fraction. Chips and XP scale with difficulty.")]
        public float amount = 10f;
        [Tooltip("Rarer entries become likelier with luck.")]
        public Rarity rarity = Rarity.Common;
    }

    /// <summary>Weighted rewards for chests, slot machines and enemy drops.</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Loot Table", fileName = "Loot_New")]
    public class LootTable : ScriptableObject
    {
        public List<LootEntry> entries = new List<LootEntry>();

        public LootEntry Roll(float luck, System.Random rng)
        {
            return WeightedPicker.Pick(entries, e => e.type == LootRewardType.Nothing
                ? e.weight * LuckModel.BadOutcomeMultiplier(luck)
                : e.weight * LuckModel.RarityMultiplier(e.rarity, luck), rng);
        }
    }

    /// <summary>Server: turns a rolled <see cref="LootEntry"/> into an actual reward.</summary>
    public static class LootRewards
    {
        /// <returns>A short description of what was won, for feedback.</returns>
        public static string Grant(LootEntry entry, PlayerCharacter player, float scale, string source)
        {
            if (entry == null || player == null) return "Nothing";
            switch (entry.type)
            {
                case LootRewardType.Chips:
                    int chips = Mathf.Max(1, Mathf.RoundToInt(entry.amount * scale));
                    player.Wallet.AddChips(chips);
                    return $"+{chips} chips";
                case LootRewardType.Xp:
                    float xp = entry.amount * scale;
                    player.Progression.AddXp(xp);
                    return $"+{xp:0} XP";
                case LootRewardType.Heal:
                    player.Health.Heal(player.Health.Max * entry.amount);
                    return $"Healed {entry.amount * 100f:0}%";
                case LootRewardType.CardOffer:
                    return player.Progression.QueueCardOffer(source) ? "Tarot card!" : "+0";
                default:
                    return "The house wins";
            }
        }
    }
}
