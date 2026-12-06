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
    /// <summary>Terminals that each sell a visible tarot card.</summary>
    public class ShopRoom : RoomController
    {
        public override void OnSpawnedInFloor()
        {
            FloorDefinition def = Floor.Definition;
            if (def.shopTerminalPrefab != null && def.cardPool != null)
            {
                float difficulty = RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f;
                List<TarotCardDefinition> stock = def.cardPool.Draw(def.cardsPerShop, 0f, null, Floor.ServerRandom);
                for (int i = 0; i < stock.Count; i++)
                {
                    Vector3 guess = Floor.PointOnRing(Data, i, stock.Count, 0.5f);
                    if (!Floor.TryFindFloorNear(guess, out Vector3 point)) continue;
                    ShopTerminal terminal = Floor.SpawnTracked(def.shopTerminalPrefab, point, Floor.FacingCenter(Data, point));
                    TarotCardDefinition card = stock[i];
                    float rarityPrice = 1f + 0.75f * (int)card.rarity;
                    terminal.Stock(card, Mathf.RoundToInt(card.basePrice * rarityPrice * difficulty));
                }
            }
            MarkCleared(false);
        }
    }
}
