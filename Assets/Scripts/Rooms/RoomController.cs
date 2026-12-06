using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Core;
using GamblersParadise.Events;
using GamblersParadise.Game;
using GamblersParadise.Player;
using UnityEngine;

namespace GamblersParadise.Rooms
{
    public enum RoomState
    {
        /// <summary>Not entered yet.</summary>
        Dormant = 0,
        /// <summary>Players are inside and its event (combat, boss) is running.</summary>
        Active = 1,
        /// <summary>Done (or has nothing to do).</summary>
        Cleared = 2,
    }

    /// <summary>
    /// Server-spawned controller for one generated room. Subclasses decide what the room does:
    /// override <see cref="OnSpawnedInFloor"/> to place things, <see cref="OnPlayerEntered"/> /
    /// <see cref="OnActivated"/> to start events, and call <see cref="MarkCleared"/> when done.
    /// </summary>
    public abstract class RoomController : NetworkBehaviour
    {
        /// <summary>Every room on this peer (clients too, for the HUD).</summary>
        public static readonly List<RoomController> All = new List<RoomController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        [Tooltip("How far players must be inside the walls to count as entering.")]
        [SerializeField] private float entryInset = 1f;
        [SerializeField] private string roomLabel = "Room";
        [TextArea] [SerializeField] private string objective = "";

        private readonly SyncVar<RoomState> _state = new SyncVar<RoomState>();
        private readonly SyncVar<RoomType> _type = new SyncVar<RoomType>();
        private readonly SyncVar<Vector3> _size = new SyncVar<Vector3>();

        private float _pollTimer;

        public RoomState State => _state.Value;
        public RoomType Type => _type.Value;
        public string Label => roomLabel;
        public virtual string Objective => objective;
        /// <summary>World bounds (server and clients).</summary>
        public Bounds Bounds => new Bounds(transform.position, _size.Value);

        /// <summary>Server only.</summary>
        public RoomData Data { get; private set; }
        /// <summary>Server only.</summary>
        public FloorManager Floor { get; private set; }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            if (!All.Contains(this)) All.Add(this);
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            All.Remove(this);
        }

        /// <summary>Server: called by <see cref="FloorManager"/> before spawning.</summary>
        public void Setup(FloorManager floor, RoomData data)
        {
            Floor = floor;
            Data = data;
            transform.position = data.Bounds.center;
            _type.Value = data.Type;
            _size.Value = data.Bounds.size;
        }

        /// <summary>Server: spots along this room's walls that keep the room walkable (see <see cref="PropPlacement"/>).</summary>
        protected List<Pose> WallSpots(int count) =>
            PropPlacement.FindWallSpots(Data, count, Floor.ServerRandom, PropPlacement.Settings.Default);

        /// <summary>Server: called right after spawning. Place interactables here.</summary>
        public virtual void OnSpawnedInFloor() { }

        private void Update()
        {
            if (!IsServerInitialized || Data == null || _state.Value != RoomState.Dormant) return;
            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0f) return;
            _pollTimer = 0.2f;

            foreach (PlayerCharacter player in PlayerCharacter.Alive)
            {
                if (!Data.Contains(player.transform.position, entryInset)) continue;
                OnPlayerEntered(player);
                break;
            }
        }

        /// <summary>Server: a living player walked in while the room was dormant. Default: activate.</summary>
        protected virtual void OnPlayerEntered(PlayerCharacter player) => Activate();

        protected void Activate()
        {
            if (_state.Value != RoomState.Dormant) return;
            _state.Value = RoomState.Active;
            GameEvents.RaiseRoomActivated(this);
            OnActivated();
        }

        protected virtual void OnActivated() { }

        /// <summary>Server: the room's event is finished.</summary>
        protected void MarkCleared(bool notify = true)
        {
            if (_state.Value == RoomState.Cleared) return;
            _state.Value = RoomState.Cleared;
            if (!notify) return;
            GameEvents.RaiseRoomCleared(this);
            Floor?.NotifyRoomCleared(this);
            OnCleared();
        }

        protected virtual void OnCleared() { }

        /// <summary>The room containing a world position, if any (any peer).</summary>
        public static RoomController FindContaining(Vector3 position)
        {
            foreach (RoomController room in All)
            {
                Bounds b = room.Bounds;
                if (position.x > b.min.x && position.x < b.max.x && position.z > b.min.z && position.z < b.max.z
                    && position.y > b.min.y - 1f && position.y < b.max.y + 1f)
                    return room;
            }
            return null;
        }
    }
}
