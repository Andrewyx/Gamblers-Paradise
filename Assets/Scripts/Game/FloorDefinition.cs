using System.Collections.Generic;
using GamblersParadise.Bosses;
using GamblersParadise.Cards;
using GamblersParadise.Content;
using GamblersParadise.Core;
using GamblersParadise.Enemies;
using GamblersParadise.Loot;
using GamblersParadise.Rooms;
using UnityEngine;

namespace GamblersParadise.Game
{
    /// <summary>
    /// Everything about one floor of the casino: layout size, how many shops and loot rooms, which
    /// enemies and bosses appear, and the prefabs used for each room type and interactable.
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Floor", fileName = "Floor_New")]
    public class FloorDefinition : GameDefinition
    {
        [Header("Layout")]
        public Vector3Int gridSize = new Vector3Int(24, 4, 24);
        [Tooltip("Room placement attempts; overlapping attempts are discarded.")]
        public int roomAttempts = 18;
        public Vector3Int roomMaxSize = new Vector3Int(5, 1, 5);
        [Tooltip("World size of one grid cell, in metres.")]
        public float cellSize = 4f;

        [Header("Rooms")]
        public int shopRooms = 1;
        public int lootRooms = 2;
        [Tooltip("Combat rooms that must be cleared before the boss fight can start (capped at how many exist).")]
        public int combatRoomsBeforeBoss = 2;
        [Tooltip("The boss room must be at least this many cells wide and deep, if any room is.")]
        [Min(1)] public int minBossRoomSize = 3;
        public RoomController startRoomPrefab;
        public RoomController combatRoomPrefab;
        public RoomController lootRoomPrefab;
        public RoomController shopRoomPrefab;
        public RoomController bossRoomPrefab;

        [Header("Combat")]
        public List<EnemyDefinition> enemies = new List<EnemyDefinition>();
        [Tooltip("Director budget for a combat room at difficulty 1 with one player.")]
        public float combatBudget = 30f;
        [Tooltip("Extra budget per square cell of room floor.")]
        public float combatBudgetPerCell = 1.5f;
        public int maxEnemiesPerRoom = 10;

        [Header("Boss")]
        public List<BossDefinition> bosses = new List<BossDefinition>();

        [Header("Loot")]
        public CardPool cardPool;
        [Tooltip("Free chest spawned for each player when a combat room is cleared.")]
        public LootChest rewardChestPrefab;
        [Tooltip("Paid safe in loot rooms.")]
        public LootChest paidChestPrefab;
        [Tooltip("Reusable gamble machine in loot rooms.")]
        public LootChest slotMachinePrefab;
        public int slotMachinesPerLootRoom = 2;
        public ShopTerminal shopTerminalPrefab;
        public int cardsPerShop = 3;
        public Pickup pickupPrefab;
        public FloorExit exitPrefab;

        public RoomController RoomPrefab(RoomType type)
        {
            switch (type)
            {
                case RoomType.Start: return startRoomPrefab;
                case RoomType.Combat: return combatRoomPrefab;
                case RoomType.Loot: return lootRoomPrefab;
                case RoomType.Shop: return shopRoomPrefab;
                case RoomType.Boss: return bossRoomPrefab;
                default: return null;
            }
        }
    }
}
