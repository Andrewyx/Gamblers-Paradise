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
    /// <summary>Slot machines and a paid safe. No fight.</summary>
    public class LootRoom : RoomController
    {
        public override void OnSpawnedInFloor()
        {
            FloorDefinition def = Floor.Definition;
            int machines = def.slotMachinePrefab != null ? def.slotMachinesPerLootRoom : 0;
            int total = machines + (def.paidChestPrefab != null ? 1 : 0);
            for (int i = 0; i < total; i++)
            {
                LootChest prefab = i < machines ? def.slotMachinePrefab : def.paidChestPrefab;
                Vector3 guess = Floor.PointOnRing(Data, i, total, 0.55f);
                if (Floor.TryFindFloorNear(guess, out Vector3 point))
                    Floor.SpawnTracked(prefab, point, Floor.FacingCenter(Data, point));
            }
            MarkCleared(false);
        }
    }
}
