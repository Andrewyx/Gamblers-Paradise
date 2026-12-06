using System.Collections.Generic;
using GamblersParadise.Abilities;
using GamblersParadise.Cards;
using GamblersParadise.Content;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Characters
{
    /// <summary>
    /// A playable character: base stats, fixed abilities, and cards only this character can draw.
    /// Add a character by creating one of these assets (and, if it needs a different body, a prefab).
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Character", fileName = "Character_New")]
    public class CharacterDefinition : GameDefinition
    {
        public StatSheet baseStats;
        public AbilityDefinition primary;
        public AbilityDefinition special;

        [Tooltip("Cards added to this character's offers on top of the floor's card pool.")]
        public List<TarotCardDefinition> exclusiveCards = new List<TarotCardDefinition>();

        public AbilityDefinition[] Abilities => new[] { primary, special };
    }
}
