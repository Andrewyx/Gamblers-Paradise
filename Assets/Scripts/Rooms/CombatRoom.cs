using System;
using System.Collections.Generic;
using FishNet.Object;
using GamblersParadise.Cards;
using GamblersParadise.Core;
using GamblersParadise.Enemies;
using GamblersParadise.Game;
using GamblersParadise.Loot;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Rooms
{
    /// <summary>Spawns a wave when players enter; clearing it pays out a free chest per player.</summary>
    public class CombatRoom : RoomController
    {
        [SerializeField] private float minSpawnDistanceFromPlayers = 6f;

        private readonly List<EnemyController> _alive = new List<EnemyController>();
        private readonly System.Random _rng = GamblersParadise.Core.SeedSource.Create();

        public override string Objective => State == RoomState.Active ? $"Clear the room ({_alive.Count} left)" : base.Objective;

        protected override void OnActivated()
        {
            FloorDefinition def = Floor.Definition;
            float difficulty = RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f;
            int players = Mathf.Max(1, PlayerCharacter.All.Count);
            float cells = Data.Bounds.size.x * Data.Bounds.size.z / (Floor.CellSize * Floor.CellSize);
            float budget = (def.combatBudget + def.combatBudgetPerCell * cells) * difficulty * (1f + 0.5f * (players - 1));

            List<EnemyDefinition> wave = WeightedPicker.SpendBudget(def.enemies, e => e.spawnCost, e => e.spawnWeight,
                budget, def.maxEnemiesPerRoom, _rng);

            foreach (EnemyDefinition enemy in wave)
            {
                if (!Floor.TryGetSpawnPoint(Data, minSpawnDistanceFromPlayers, out Vector3 point)) continue;
                EnemyController spawned = Floor.SpawnEnemy(enemy, point);
                if (spawned == null) continue;
                _alive.Add(spawned);
                spawned.Killed += OnEnemyKilled;
            }

            if (_alive.Count == 0) MarkCleared();
            else AnnounceRpc($"Ambush! {_alive.Count} enemies");
        }

        private void OnEnemyKilled(EnemyController enemy)
        {
            _alive.Remove(enemy);
            if (_alive.Count == 0) MarkCleared();
        }

        protected override void OnCleared()
        {
            FloorDefinition def = Floor.Definition;
            if (def.rewardChestPrefab != null)
            {
                int count = Mathf.Max(1, PlayerCharacter.All.Count);
                List<Pose> spots = WallSpots(count);
                // A room with no usable wall space still pays out, in the middle.
                if (spots.Count == 0 && Floor.TryFindFloorNear(Data.FloorCenter, out Vector3 centre))
                    spots.Add(new Pose(centre, Floor.FacingStart(centre)));
                for (int i = 0; i < count && spots.Count > 0; i++)
                {
                    Pose spot = spots[i % spots.Count];
                    int besideSpot = i / spots.Count; // More players than spots: line extra safes up alongside.
                    Vector3 position = spot.position + spot.rotation * Vector3.right * (1.4f * besideSpot);
                    LootChest chest = Floor.SpawnTracked(def.rewardChestPrefab, position, spot.rotation);
                    chest.SetCost(0);
                }
            }
            AnnounceRpc("Room cleared! The house pays out.");
        }

        [ObserversRpc]
        private void AnnounceRpc(string message) => Toasts.Show(message);
    }
}
