using System.Collections.Generic;
using System.Text;
using GamblersParadise.Characters;
using GamblersParadise.Content;
using GamblersParadise.Core;
using UnityEngine;

namespace GamblersParadise.Cards
{
    /// <summary>
    /// A tarot card upgrade. Players pick 1 of 3 on level-up or from loot. Behaviour comes from its
    /// <see cref="effects"/> list.
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Tarot Card", fileName = "Card_New")]
    public class TarotCardDefinition : GameDefinition
    {
        [Tooltip("Roman numeral shown on the card, e.g. XI.")]
        public string numeral = "0";
        public Rarity rarity = Rarity.Common;
        [Tooltip("Base chance to appear, before luck.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("0 = unlimited copies.")]
        [Min(0)] public int maxStacks;
        [Tooltip("Leave empty for all characters. Otherwise only these characters can be offered the card.")]
        public List<CharacterDefinition> allowedCharacters = new List<CharacterDefinition>();
        [Tooltip("Price in chips at shops.")]
        [Min(0)] public int basePrice = 25;

        [SerializeReference] public List<CardEffect> effects = new List<CardEffect>();

        public override string Description
        {
            get
            {
                string flavor = base.Description;
                var sb = new StringBuilder();
                foreach (CardEffect e in effects)
                {
                    if (e == null) continue;
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(e.Describe());
                }
                if (!string.IsNullOrEmpty(flavor)) sb.Append(sb.Length > 0 ? "\n\n" : "").Append(flavor);
                return sb.ToString();
            }
        }

        public bool IsAllowedFor(CharacterDefinition character)
        {
            return allowedCharacters == null || allowedCharacters.Count == 0 || allowedCharacters.Contains(character);
        }

        public static Color RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return new Color(0.35f, 0.85f, 0.45f);
                case Rarity.Rare: return new Color(0.35f, 0.6f, 1f);
                case Rarity.Legendary: return new Color(1f, 0.75f, 0.2f);
                default: return new Color(0.85f, 0.85f, 0.85f);
            }
        }
    }
}
