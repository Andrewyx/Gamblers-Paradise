using System;

namespace GamblersParadise.Core
{
    public enum ModifierKind
    {
        /// <summary>Added to the base value.</summary>
        Flat = 0,
        /// <summary>Summed with other PercentAdd modifiers, then applied once: x (1 + sum).</summary>
        PercentAdd = 1,
        /// <summary>Applied multiplicatively, each on its own: x (1 + value).</summary>
        PercentMult = 2,
    }

    /// <summary>
    /// A single change to one stat. <see cref="Source"/> identifies who added it (a card, the
    /// difficulty scaler, a buff) so it can be removed later without touching other modifiers.
    /// </summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public ModifierKind Kind;
        public float Value;

        [NonSerialized] public object Source;

        public StatModifier(StatType stat, ModifierKind kind, float value, object source = null)
        {
            Stat = stat;
            Kind = kind;
            Value = value;
            Source = source;
        }

        public StatModifier WithSource(object source) => new StatModifier(Stat, Kind, Value, source);

        /// <summary>Human-readable text, e.g. "+15% Damage" or "+20 Max Health".</summary>
        public string Describe()
        {
            string sign = Value >= 0 ? "+" : "";
            string stat = StatNames.Get(Stat);
            switch (Kind)
            {
                case ModifierKind.Flat:
                    return Stat == StatType.CritChance || Stat == StatType.CooldownReduction
                        ? $"{sign}{Value * 100f:0.#}% {stat}"
                        : $"{sign}{Value:0.##} {stat}";
                default:
                    return $"{sign}{Value * 100f:0.#}% {stat}";
            }
        }
    }

    public static class StatNames
    {
        public static string Get(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return "Max Health";
                case StatType.AttackSpeed: return "Attack Speed";
                case StatType.MoveSpeed: return "Move Speed";
                case StatType.CritChance: return "Crit Chance";
                case StatType.CooldownReduction: return "Cooldown Reduction";
                default: return stat.ToString();
            }
        }
    }
}
