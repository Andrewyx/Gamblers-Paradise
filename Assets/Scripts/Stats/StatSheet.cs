using System;
using System.Collections.Generic;
using GamblersParadise.Core;
using UnityEngine;

namespace GamblersParadise.Stats
{
    /// <summary>Base stat values for a character or enemy. Unlisted stats use <see cref="StatDefaults"/>.</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Stat Sheet", fileName = "Stats_New")]
    public class StatSheet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public StatType stat;
            public float value;

            public Entry(StatType stat, float value)
            {
                this.stat = stat;
                this.value = value;
            }
        }

        [SerializeField] private List<Entry> values = new List<Entry>();

        public IReadOnlyList<Entry> Values => values;

        public void SetValues(IEnumerable<Entry> entries) => values = new List<Entry>(entries);

        public void ApplyTo(StatBlock block)
        {
            foreach (Entry e in values)
                block.SetBase(e.stat, e.value);
        }
    }
}
