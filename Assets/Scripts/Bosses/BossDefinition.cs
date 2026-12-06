using System;
using System.Collections.Generic;
using GamblersParadise.Enemies;
using UnityEngine;

namespace GamblersParadise.Bosses
{
    [Serializable]
    public class BossPhase
    {
        public string name = "Phase";
        [Tooltip("The phase starts once the boss's health fraction drops to this or below. The first phase should use 1.")]
        [Range(0f, 1f)] public float startsAtHealth = 1f;
        [TextArea] public string announcement;
    }

    /// <summary>
    /// A boss is an enemy plus ordered phases. What happens in each phase comes from
    /// <see cref="BossMechanic"/> components on the boss prefab (puzzles, shields, add waves...).
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Boss", fileName = "Boss_New")]
    public class BossDefinition : EnemyDefinition
    {
        public string title = "The House";
        public List<BossPhase> phases = new List<BossPhase> { new BossPhase { name = "Phase 1", startsAtHealth = 1f } };

        /// <summary>Index of the phase for a health fraction (phases sorted by descending threshold).</summary>
        public int PhaseFor(float healthFraction)
        {
            int phase = 0;
            for (int i = 0; i < phases.Count; i++)
                if (healthFraction <= phases[i].startsAtHealth) phase = i;
            return phase;
        }
    }
}
