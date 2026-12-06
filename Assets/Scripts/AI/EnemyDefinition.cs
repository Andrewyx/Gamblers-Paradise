using GamblersParadise.Abilities;
using GamblersParadise.Content;
using GamblersParadise.Loot;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Enemies
{
    public enum EnemyArchetype
    {
        /// <summary>Runs at the player and attacks up close.</summary>
        Melee,
        /// <summary>Keeps its distance and attacks from range.</summary>
        Ranged,
    }

    /// <summary>
    /// Everything that makes an enemy type: body prefab, stats, attacks, AI ranges, how much it
    /// costs the director to spawn, and what it drops.
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Enemy", fileName = "Enemy_New")]
    public class EnemyDefinition : GameDefinition
    {
        [Header("Body")]
        public EnemyController prefab;
        public StatSheet stats;

        [Header("Abilities")]
        public AbilityDefinition attack;
        [Tooltip("Optional second ability, used when the target is within Special Range.")]
        public AbilityDefinition special;

        [Header("AI")]
        public EnemyArchetype archetype = EnemyArchetype.Melee;
        [Min(0f)] public float aggroRange = 40f;
        [Tooltip("Attacks when the target is this close and visible.")]
        [Min(0f)] public float attackRange = 2.5f;
        [Tooltip("Ranged enemies try to stay about this far from their target.")]
        [Min(0f)] public float preferredDistance;
        [Min(0f)] public float specialRange = 6f;

        [Header("Director")]
        [Tooltip("Budget the combat director spends to spawn one.")]
        [Min(0.1f)] public float spawnCost = 10f;
        [Min(0f)] public float spawnWeight = 1f;

        [Header("Difficulty scaling (per point of difficulty above 1)")]
        public float healthPerDifficulty = 0.4f;
        public float damagePerDifficulty = 0.2f;

        [Header("Rewards (shared by every player)")]
        [Min(0f)] public float xpReward = 6f;
        [Min(0)] public int chipReward = 3;
        [Tooltip("Optional extra drop rolled on death; spawned as a pickup.")]
        public LootTable dropTable;
    }
}
