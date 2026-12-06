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
            // The vault first, so a cramped room still gets it; slot machines fill whatever space is left.
            var props = new List<LootChest>();
            if (def.paidChestPrefab != null) props.Add(def.paidChestPrefab);
            if (def.slotMachinePrefab != null)
                for (int i = 0; i < def.slotMachinesPerLootRoom; i++) props.Add(def.slotMachinePrefab);

            List<Pose> spots = WallSpots(props.Count);
            for (int i = 0; i < spots.Count; i++) Floor.SpawnTracked(props[i], spots[i].position, spots[i].rotation);
            MarkCleared(false);
        }
    }
}
