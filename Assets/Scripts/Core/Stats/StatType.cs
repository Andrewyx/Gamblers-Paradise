namespace GamblersParadise.Core
{
    /// <summary>
    /// Every stat an entity (player, enemy, boss) can have. Add new stats at the end so serialized
    /// assets keep their values.
    /// </summary>
    public enum StatType
    {
        /// <summary>Maximum hit points.</summary>
        MaxHealth = 0,
        /// <summary>Base damage. Abilities deal Damage x their damage coefficient.</summary>
        Damage = 1,
        /// <summary>Multiplier on how fast primary abilities recover (1 = normal).</summary>
        AttackSpeed = 2,
        /// <summary>Movement speed in metres per second.</summary>
        MoveSpeed = 3,
        /// <summary>Damage reduction: incoming x 100 / (100 + Armor).</summary>
        Armor = 4,
        /// <summary>Chance (0-1) for a hit to deal double damage.</summary>
        CritChance = 5,
        /// <summary>Fraction (0-0.9) taken off special ability cooldowns.</summary>
        CooldownReduction = 6,
        /// <summary>Shifts tarot card and loot odds toward rarer outcomes.</summary>
        Luck = 7,
    }

    /// <summary>Default base values used when a stat sheet doesn't set a stat.</summary>
    public static class StatDefaults
    {
        public static float Get(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return 100f;
                case StatType.Damage: return 10f;
                case StatType.AttackSpeed: return 1f;
                case StatType.MoveSpeed: return 7f;
                case StatType.CritChance: return 0.01f;
                default: return 0f;
            }
        }

        /// <summary>Clamps a computed stat to its legal range.</summary>
        public static float Clamp(StatType stat, float value)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return value < 1f ? 1f : value;
                case StatType.AttackSpeed: return value < 0.1f ? 0.1f : value;
                case StatType.MoveSpeed: return value < 0f ? 0f : value;
                case StatType.CritChance: return value < 0f ? 0f : value > 1f ? 1f : value;
                case StatType.CooldownReduction: return value < 0f ? 0f : value > 0.9f ? 0.9f : value;
                case StatType.Damage: return value < 0f ? 0f : value;
                default: return value;
            }
        }
    }
}
