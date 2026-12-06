using System;
using System.Collections.Generic;
using FishNet.Component.Spawning;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Bosses;
using GamblersParadise.Core;
using GamblersParadise.Enemies;
using GamblersParadise.Events;
using GamblersParadise.Loot;
using GamblersParadise.Player;
using GamblersParadise.Rooms;
using GamblersParadise.UI;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace GamblersParadise.Game
{
    /// <summary>
    /// Builds and runs one floor. The server picks a seed and every peer generates the same
    /// geometry locally from it; the server then bakes the NavMesh, assigns room types, spawns the
    /// networked room controllers, and places the players. Also the spawn/teardown helper for
    /// everything that belongs to the floor.
    /// </summary>
    public class FloorManager : NetworkBehaviour
    {
        public static FloorManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [SerializeField] private Generator3D generator;
        [Tooltip("Height above the floor to place a player's root (half the capsule plus a little).")]
        [SerializeField] private float playerSpawnHeight = 1.1f;

        private readonly SyncVar<int> _definitionIndex = new SyncVar<int>();
        private readonly SyncVar<int> _seed = new SyncVar<int>();
        private readonly SyncVar<int> _version = new SyncVar<int>();
        private readonly SyncVar<int> _clearedCombatRooms = new SyncVar<int>();
        private readonly SyncVar<int> _combatRoomsNeeded = new SyncVar<int>();
        private readonly SyncVar<bool> _complete = new SyncVar<bool>();

        private readonly List<NetworkObject> _tracked = new List<NetworkObject>();
        private System.Random _rng = new System.Random();
        private FloorLayout _layout;
        private int _builtVersion;
        private Transform _playerSpawnPoint;

        /// <summary>Every peer: raised after this peer generated a floor's geometry.</summary>
        public event Action FloorGenerated;

        public FloorDefinition Definition => RunManager.Instance != null ? RunManager.Instance.GetFloorDefinition(_definitionIndex.Value) : null;
        public FloorLayout Layout => _layout;
        public float CellSize => _layout != null ? _layout.CellSize : 1f;
        public int ClearedCombatRooms => _clearedCombatRooms.Value;
        public int CombatRoomsNeededForBoss => _combatRoomsNeeded.Value;
        public bool IsComplete => _complete.Value;
        /// <summary>Server: random source for floor content.</summary>
        public System.Random ServerRandom => _rng;

        private void Awake()
        {
            Instance = this;
            _version.OnChange += OnVersionChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // Late joiners: build whatever floor the server is on.
            if (!IsServerInitialized && _version.Value > 0 && _builtVersion != _version.Value) GenerateLocal();
        }

        // ---------------- Building ----------------

        /// <summary>Server: tear down the current floor and build a new one.</summary>
        public void BuildFloor(int definitionIndex, int seed)
        {
            if (!IsServerInitialized) return;
            Teardown();

            _rng = new System.Random(seed);
            _definitionIndex.Value = definitionIndex;
            _seed.Value = seed;
            _clearedCombatRooms.Value = 0;
            _complete.Value = false;
            _version.Value++;

            GenerateLocal();
            PopulateServer();
        }

        private void OnVersionChanged(int previous, int next, bool asServer)
        {
            // The server generates in BuildFloor; clients generate when the new version arrives.
            if (asServer || IsServerInitialized) return;
            GenerateLocal();
        }

        private void GenerateLocal()
        {
            FloorDefinition def = Definition;
            if (def == null || generator == null)
            {
                Debug.LogError("FloorManager: missing floor definition or generator.", this);
                return;
            }
            _layout = generator.Generate(_seed.Value, def.gridSize, def.roomAttempts, def.roomMaxSize, def.cellSize);
            _builtVersion = _version.Value;
            FloorGenerated?.Invoke();
        }

        private void PopulateServer()
        {
            FloorDefinition def = Definition;
            if (_layout == null || _layout.Rooms.Count == 0) return;

            // The level was instantiated this frame and auto-sync is off: push it to the physics scene so
            // raycasts (prop placement, spawn checks) can see the walls right away.
            Physics.SyncTransforms();

            NavMeshSurface surface = _layout.Root.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            // Ask for the configured arena size, or the biggest room this layout has if none is that big.
            float largest = 0f;
            for (int i = 0; i < _layout.Rooms.Count; i++)
                if (i != _layout.StartIndex) largest = Mathf.Max(largest, MinSide(_layout.Rooms[i]));
            float minArena = Mathf.Min(def.minBossRoomSize * _layout.CellSize, largest);
            RoomType[] types = RoomTypeAssigner.Assign(_layout.Rooms.Count, _layout.Connections, _layout.StartIndex,
                def.shopRooms, def.lootRooms, new System.Random(_seed.Value),
                i => MinSide(_layout.Rooms[i]) >= minArena - 0.01f);

            int combatRooms = 0;
            for (int i = 0; i < _layout.Rooms.Count; i++)
            {
                RoomData room = _layout.Rooms[i];
                room.Type = types[i];
                if (room.Type == RoomType.Combat) combatRooms++;

                RoomController prefab = def.RoomPrefab(room.Type);
                if (prefab == null) continue;
                RoomController controller = Instantiate(prefab);
                controller.name = $"{room.Type}Room_{i}";
                controller.Setup(this, room);
                ServerManager.Spawn(controller.gameObject);
                _tracked.Add(controller.NetworkObject);
                controller.OnSpawnedInFloor();
            }
            _combatRoomsNeeded.Value = Mathf.Min(def.combatRoomsBeforeBoss, combatRooms);

            UpdatePlayerSpawnPoint();
            int index = 0;
            foreach (PlayerCharacter player in PlayerCharacter.All) PlacePlayer(player, index++);

            int floor = RunManager.Instance != null ? RunManager.Instance.FloorNumber : 0;
            GameEvents.RaiseFloorStarted(floor);
            AnnounceRpc($"Floor {floor + 1}: {def.DisplayName}");
        }

        /// <summary>Server: despawn everything this floor spawned.</summary>
        public void Teardown()
        {
            if (!IsServerInitialized) return;
            foreach (NetworkObject nob in _tracked)
                if (nob != null && nob.IsSpawned) ServerManager.Despawn(nob);
            _tracked.Clear();
        }

        // ---------------- Progress ----------------

        public void NotifyRoomCleared(RoomController room)
        {
            if (IsServerInitialized && room.Type == RoomType.Combat) _clearedCombatRooms.Value++;
        }

        public void CompleteFloor(BossRoom bossRoom)
        {
            if (!IsServerInitialized || _complete.Value) return;
            _complete.Value = true;
            FloorDefinition def = Definition;
            if (def.exitPrefab != null && TryFindFloorNear(bossRoom.Data.FloorCenter, out Vector3 point))
                SpawnTracked(def.exitPrefab, point, FacingStart(point));
            int floor = RunManager.Instance != null ? RunManager.Instance.FloorNumber : 0;
            GameEvents.RaiseFloorCompleted(floor);
            AnnounceRpc("The House is broken! Use the exit to descend.");
        }

        public BossDefinition PickBoss()
        {
            FloorDefinition def = Definition;
            if (def == null || def.bosses.Count == 0) return null;
            return def.bosses[_rng.Next(def.bosses.Count)];
        }

        // ---------------- Spawning helpers (server) ----------------

        /// <summary>Spawn a networked prefab that is removed with the floor.</summary>
        public T SpawnTracked<T>(T prefab, Vector3 position, Quaternion rotation, Action<T> beforeSpawn = null) where T : Component
        {
            if (!IsServerInitialized || prefab == null) return null;
            T instance = Instantiate(prefab, position, rotation);
            beforeSpawn?.Invoke(instance);
            ServerManager.Spawn(instance.gameObject);
            var nob = instance.GetComponent<NetworkObject>();
            if (nob != null) _tracked.Add(nob);
            return instance;
        }

        public EnemyController SpawnEnemy(EnemyDefinition enemy, Vector3 position, Action<EnemyController> beforeSpawn = null)
        {
            if (enemy == null || enemy.prefab == null) return null;
            Quaternion facing = Quaternion.Euler(0f, (float)_rng.NextDouble() * 360f, 0f);
            return SpawnTracked(enemy.prefab, position, facing, beforeSpawn);
        }

        public void SpawnPickup(LootEntry entry, Vector3 position)
        {
            FloorDefinition def = Definition;
            if (def == null || def.pickupPrefab == null) return;
            SpawnTracked(def.pickupPrefab, position, Quaternion.identity, p => p.Configure(entry.type, entry.amount));
        }

        private static float MinSide(RoomData room) => Mathf.Min(room.Bounds.size.x, room.Bounds.size.z);

        /// <summary>Snap a point to the nearest walkable floor.</summary>
        public bool TryFindFloorNear(Vector3 guess, out Vector3 point)
        {
            float range = CellSize * 1.5f;
            if (NavMesh.SamplePosition(guess, out NavMeshHit hit, range, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
            Vector3 from = guess + Vector3.up * (CellSize * 0.9f);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit rh, CellSize * 2f, ~0, QueryTriggerInteraction.Ignore))
            {
                point = rh.point;
                return true;
            }
            point = guess;
            return false;
        }

        /// <summary>A random floor point in a room at least <paramref name="minDistanceFromPlayers"/> from every player.</summary>
        public bool TryGetSpawnPoint(RoomData room, float minDistanceFromPlayers, out Vector3 point)
        {
            float margin = CellSize * 0.4f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                if (!TryFindFloorNear(room.RandomPoint(_rng, margin), out point)) continue;
                if (!room.Contains(point)) continue;
                bool farEnough = true;
                foreach (PlayerCharacter p in PlayerCharacter.Alive)
                    if ((p.transform.position - point).sqrMagnitude < minDistanceFromPlayers * minDistanceFromPlayers)
                        farEnough = false;
                if (farEnough || attempt > 8) return true;
            }
            return TryFindFloorNear(room.FloorCenter, out point);
        }

        /// <summary>Evenly spaced points on a ring inside a room (for placing shops, machines).</summary>
        public Vector3 PointOnRing(RoomData room, int index, int count, float fraction)
        {
            Vector3 extents = room.Bounds.extents;
            float radius = Mathf.Max(0.5f, Mathf.Min(extents.x, extents.z) * fraction);
            float angle = count > 0 ? 360f / count * index : 0f;
            return room.FloorCenter + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
        }

        public Quaternion FacingCenter(RoomData room, Vector3 from)
        {
            Vector3 dir = room.FloorCenter - from;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        }

        public Quaternion FacingStart(Vector3 from)
        {
            if (_layout?.Start == null) return Quaternion.identity;
            Vector3 dir = _layout.Start.FloorCenter - from;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        }

        // ---------------- Players ----------------

        // Players who join mid-floor spawn at the PlayerSpawner point (see UpdatePlayerSpawnPoint),
        // so only existing players are moved when a floor is built.
        private void PlacePlayer(PlayerCharacter player, int index)
        {
            if (player == null || _layout?.Start == null) return;
            Vector3 guess = PointOnRing(_layout.Start, index, Mathf.Max(4, PlayerCharacter.All.Count), 0.3f);
            if (!TryFindFloorNear(guess, out Vector3 point)) point = _layout.Start.FloorCenter;
            player.Teleport(point + Vector3.up * playerSpawnHeight, 0f);
        }

        /// <summary>Point FishNet's PlayerSpawner at the start room so new players spawn on the floor.</summary>
        private void UpdatePlayerSpawnPoint()
        {
            var spawner = FindFirstObjectByType<PlayerSpawner>();
            if (spawner == null || _layout?.Start == null) return;
            if (_playerSpawnPoint == null)
            {
                _playerSpawnPoint = new GameObject("PlayerSpawnPoint").transform;
                _playerSpawnPoint.SetParent(transform, false);
            }
            if (!TryFindFloorNear(_layout.Start.FloorCenter, out Vector3 point)) point = _layout.Start.FloorCenter;
            _playerSpawnPoint.position = point + Vector3.up * playerSpawnHeight;
            spawner.Spawns = new[] { _playerSpawnPoint };
        }

        [ObserversRpc]
        private void AnnounceRpc(string message) => Toasts.Show(message, 4f);
    }
}
