using System;
using System.Collections.Generic;
using GamblersParadise.Core;
using UnityEngine;

namespace GamblersParadise.Cards
{
    /// <summary>The cards that can be offered. Luck shifts the odds toward rarer cards.</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Card Pool", fileName = "CardPool_New")]
    public class CardPool : ScriptableObject
    {
        public List<TarotCardDefinition> cards = new List<TarotCardDefinition>();

        /// <param name="filter">Return false to exclude a card (wrong character, max stacks reached).</param>
        public List<TarotCardDefinition> Draw(int count, float luck, Func<TarotCardDefinition, bool> filter,
            System.Random rng, IEnumerable<TarotCardDefinition> extraCards = null)
        {
            var candidates = new List<TarotCardDefinition>();
            void Consider(TarotCardDefinition card)
            {
                if (card == null || candidates.Contains(card)) return;
                if (filter != null && !filter(card)) return;
                candidates.Add(card);
            }
            foreach (TarotCardDefinition card in cards) Consider(card);
            if (extraCards != null) foreach (TarotCardDefinition card in extraCards) Consider(card);

            return WeightedPicker.PickDistinct(candidates,
                c => c.weight * LuckModel.RarityMultiplier(c.rarity, luck), count, rng);
        }
    }
}
