using System;
using System.Collections.Generic;
using System.Text;
using GamblersParadise.Abilities;
using GamblersParadise.Core;
using GamblersParadise.Player;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Cards
{
    /// <summary>Who a card is being applied to. Server only.</summary>
    public sealed class CardContext
    {
        public PlayerCharacter Player;
        public EntityStats Stats;
        public AbilityController Abilities;
        /// <summary>Unique per owned copy of a card; use it as the source for anything you add.</summary>
        public object Source;
        /// <summary>How many copies of this card the player now holds (1 for the first).</summary>
        public int Stack;
    }

    /// <summary>
    /// One thing a tarot card does. Cards hold a list of these (Unity [SerializeReference]), so
    /// new behaviour (ability changes, on-kill triggers, ...) is a new subclass and needs no change
    /// to the card system. Effects run on the server.
    /// </summary>
    [Serializable]
    public abstract class CardEffect
    {
        public abstract void Apply(CardContext context);
        public abstract void Remove(CardContext context);
        public abstract string Describe();
    }

    /// <summary>Adds stat modifiers for as long as the card is held.</summary>
    [Serializable]
    public class StatCardEffect : CardEffect
    {
        public List<StatModifier> modifiers = new List<StatModifier>();

        public StatCardEffect() { }

        public StatCardEffect(params StatModifier[] mods) => modifiers = new List<StatModifier>(mods);

        public override void Apply(CardContext context)
        {
            foreach (StatModifier m in modifiers)
                context.Stats.AddModifier(m.WithSource(context.Source));
        }

        public override void Remove(CardContext context) => context.Stats.RemoveModifiersFromSource(context.Source);

        public override string Describe()
        {
            var sb = new StringBuilder();
            foreach (StatModifier m in modifiers)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(m.Describe());
            }
            return sb.ToString();
        }
    }

    /// <summary>Heals the player once when the card is taken.</summary>
    [Serializable]
    public class HealCardEffect : CardEffect
    {
        [Range(0f, 1f)] public float fractionOfMaxHealth = 0.5f;

        public override void Apply(CardContext context)
        {
            var health = context.Player.GetComponent<Combat.Health>();
            if (health != null) health.Heal(health.Max * fractionOfMaxHealth);
        }

        public override void Remove(CardContext context) { }

        public override string Describe() => $"Heal {fractionOfMaxHealth * 100f:0}% of Max Health";
    }
}
