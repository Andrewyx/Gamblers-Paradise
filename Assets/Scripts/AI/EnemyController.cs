using System;
using System.Collections.Generic;
using FishNet.Object;
using GamblersParadise.Abilities;
using GamblersParadise.Combat;
using GamblersParadise.Core;
using GamblersParadise.Events;
using GamblersParadise.Game;
using GamblersParadise.Loot;
using GamblersParadise.Player;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Enemies
{
    /// <summary>
    /// Sets an enemy up from its <see cref="EnemyDefinition"/> (scaled by difficulty) and handles
    /// its death: shared XP and chips, drops, and despawning.
    /// </summary>
    [RequireComponent(typeof(EntityStats), typeof(Health), typeof(AbilityController))]
    public class EnemyController : NetworkBehaviour
    {
        /// <summary>Server: every living enemy.</summary>
        public static readonly List<EnemyController> Active = new List<EnemyController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        [SerializeField] private EnemyDefinition definition;
        [Tooltip("Non-networked effect played on every client when it dies.")]
        [SerializeField] private GameObject deathEffect;
        [SerializeField] private AudioClip deathSound;

        private readonly System.Random _rng = GamblersParadise.Core.SeedSource.Create();
        private bool _initialized;
        private readonly object _difficultySource = new object();

        /// <summary>Server: raised once when this enemy dies, before it despawns.</summary>
        public event Action<EnemyController> Killed;

        public EnemyDefinition Definition => definition;
        public EntityStats Stats { get; private set; }
        public Health Health { get; private set; }
        public AbilityController Abilities { get; private set; }

        private void Awake()
        {
            Stats = GetComponent<EntityStats>();
            Health = GetComponent<Health>();
            Abilities = GetComponent<AbilityController>();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            Active.Add(this);
            Health.Died += OnDied;
            if (!_initialized) Initialize(definition, RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Active.Remove(this);
            Health.Died -= OnDied;
        }

        /// <summary>Server: apply a definition and difficulty. Call right after spawning, or let OnStartServer do it.</summary>
        public void Initialize(EnemyDefinition def, float difficulty)
        {
            if (!IsServerInitialized || def == null) return;
            _initialized = true;
            definition = def;
            Health.SetTeam(Team.Enemies);
            Stats.Initialize(def.stats);

            float extra = Mathf.Max(0f, difficulty - 1f);
            if (extra > 0f)
            {
                Stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.PercentAdd, def.healthPerDifficulty * extra, _difficultySource));
                Stats.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentAdd, def.damagePerDifficulty * extra, _difficultySource));
            }

            Abilities.SetAbilities(def.attack, def.special);
            Health.ResetToFull();
        }

        private void OnDied(DamageInfo info)
        {
            float difficulty = RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f;
            if (definition != null)
            {
                int chips = Mathf.RoundToInt(definition.chipReward * difficulty);
                foreach (PlayerCharacter player in PlayerCharacter.All)
                {
                    if (player == null) continue;
                    player.Progression.AddXp(definition.xpReward * difficulty);
                    player.Wallet.AddChips(chips);
                }
                DropLoot();
            }

            GameEvents.RaiseEnemyKilled(this, info);
            Killed?.Invoke(this);
            DeathRpc(transform.position);
            Despawn(gameObject);
        }

        private void DropLoot()
        {
            if (definition.dropTable == null || FloorManager.Instance == null) return;
            float luck = 0f;
            foreach (PlayerCharacter p in PlayerCharacter.Alive) luck = Mathf.Max(luck, p.Stats.Get(StatType.Luck));
            LootEntry entry = definition.dropTable.Roll(luck, _rng);
            if (entry == null || entry.type == LootRewardType.Nothing) return;
            FloorManager.Instance.SpawnPickup(entry, transform.position + Vector3.up * 0.5f);
        }

        [ObserversRpc]
        private void DeathRpc(Vector3 position)
        {
            if (deathEffect != null) Destroy(Instantiate(deathEffect, position + Vector3.up, Quaternion.identity), 4f);
            if (deathSound != null) AudioSource.PlayClipAtPoint(deathSound, position, 0.7f);
        }
    }
}
