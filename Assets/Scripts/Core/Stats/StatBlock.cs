using System;
using System.Collections.Generic;

namespace GamblersParadise.Core
{
    /// <summary>
    /// Base stat values plus a list of modifiers. Final value =
    /// (base + sum(Flat)) x (1 + sum(PercentAdd)) x product(1 + PercentMult), then clamped.
    /// Pure C#, so it can be unit-tested and used by any entity.
    /// </summary>
    public sealed class StatBlock
    {
        private static readonly StatType[] AllStatTypes = (StatType[])Enum.GetValues(typeof(StatType));

        private readonly Dictionary<StatType, float> _base = new Dictionary<StatType, float>();
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();

        /// <summary>Raised once for each stat whose inputs changed.</summary>
        public event Action<StatType> Changed;

        public static IReadOnlyList<StatType> AllStats => AllStatTypes;

        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        public float GetBase(StatType stat) => _base.TryGetValue(stat, out float v) ? v : StatDefaults.Get(stat);

        public void SetBase(StatType stat, float value)
        {
            _base[stat] = value;
            Changed?.Invoke(stat);
        }

        /// <summary>Removes every base value and modifier, reverting to <see cref="StatDefaults"/>.</summary>
        public void Reset()
        {
            _base.Clear();
            _modifiers.Clear();
            foreach (StatType stat in AllStatTypes)
                Changed?.Invoke(stat);
        }

        public void AddModifier(StatModifier modifier)
        {
            _modifiers.Add(modifier);
            Changed?.Invoke(modifier.Stat);
        }

        /// <summary>Removes all modifiers added by <paramref name="source"/>. Returns how many were removed.</summary>
        public int RemoveAllFromSource(object source)
        {
            if (source == null) return 0;
            var touched = new HashSet<StatType>();
            int removed = 0;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(_modifiers[i].Source, source)) continue;
                touched.Add(_modifiers[i].Stat);
                _modifiers.RemoveAt(i);
                removed++;
            }
            foreach (StatType stat in touched)
                Changed?.Invoke(stat);
            return removed;
        }

        public float Get(StatType stat)
        {
            float flat = 0f, percentAdd = 0f, mult = 1f;
            foreach (StatModifier m in _modifiers)
            {
                if (m.Stat != stat) continue;
                switch (m.Kind)
                {
                    case ModifierKind.Flat: flat += m.Value; break;
                    case ModifierKind.PercentAdd: percentAdd += m.Value; break;
                    case ModifierKind.PercentMult: mult *= 1f + m.Value; break;
                }
            }
            float value = (GetBase(stat) + flat) * (1f + percentAdd) * mult;
            return StatDefaults.Clamp(stat, value);
        }
    }
}
